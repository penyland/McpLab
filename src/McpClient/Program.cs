using Azure;
using Azure.AI.Inference;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text.Json;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddEnvironmentVariables()
    .AddUserSecrets<Program>();

var endpoint = "https://models.inference.ai.azure.com";
var token = builder.Configuration["AZURE_OPENAI_KEY"] ?? throw new ArgumentNullException("AZURE_OPENAI_KEY");
var client = new ChatCompletionsClient(new Uri(endpoint), new AzureKeyCredential(token));
var chatHistory = new List<ChatRequestMessage>
{
    new ChatRequestSystemMessage("You are a helpful assistant that can perform calculations."),
};

var clientTransport = new StdioClientTransport(new()
{
    Name = "Demo Server",
    Command = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\McpConsoleServer\bin\Debug\net9.0\McpConsoleServer"))
});

await using var mcpClient = await McpClientFactory.CreateAsync(clientTransport);

foreach (var tool in await mcpClient.ListToolsAsync())
{
    Console.WriteLine($"{tool.Name} ({tool.Description})");
}

async Task<List<ChatCompletionsToolDefinition>> GetMcpTools()
{
    Console.WriteLine("Listing tools");
    var tools = await mcpClient.ListToolsAsync();

    List<ChatCompletionsToolDefinition> toolDefinitions = new List<ChatCompletionsToolDefinition>();

    foreach (var tool in tools)
    {
        tool.JsonSchema.TryGetProperty("properties", out JsonElement propertiesElement);
        var def = ConvertFrom(tool.Name, tool.Description, propertiesElement);
        toolDefinitions.Add(def);

        Console.WriteLine($"Properties: {propertiesElement}");
    }

    return toolDefinitions;
}

ChatCompletionsToolDefinition ConvertFrom(string name, string description, JsonElement jsonElement)
{
    // convert the tool to a function definition
    FunctionDefinition functionDefinition = new FunctionDefinition(name)
    {
        Description = description,
        Parameters = BinaryData.FromObjectAsJson(new
        {
            Type = "object",
            Properties = jsonElement
        },
        new JsonSerializerOptions() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
    };

    // create a tool definition
    ChatCompletionsToolDefinition toolDefinition = new ChatCompletionsToolDefinition(functionDefinition);
    return toolDefinition;
}

var tools = await GetMcpTools();

for (int i = 0; i < tools.Count; i++)
{
    var tool = tools[i];
    Console.WriteLine($"Tool {i + 1}: {tool.Name} - {tool.Description}");
    Console.WriteLine($"Parameters: {tool.Parameters}");
}

var userMessage = "add 2 and 4";

chatHistory.Add(new ChatRequestUserMessage(userMessage));

var options = new ChatCompletionsOptions(chatHistory)
{
    Model = "gpt-4o-mini",
    Tools = { tools[0] },
};

var response = await client.CompleteAsync(options);
var chatResponse = response.Value;

Console.WriteLine(chatResponse.Content);

// Check if the response contains a tool call
var calls = chatResponse.ToolCalls.FirstOrDefault();
for (int i = 0; i < response.Value.ToolCalls.Count; i++)
{
    var call = response.Value.ToolCalls[i];
    Console.WriteLine($"Tool Call {i + 1}: {call.Name} with arguments: {call.Arguments}");

    var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(call.Arguments);
    var result = await mcpClient.CallToolAsync(
        call.Name,
        dict!,
        cancellationToken: CancellationToken.None);

    var str = ((TextContentBlock)(result.Content.First(c => c.Type == "text"))).Text;
    Console.WriteLine($"Result: {str}");
}
