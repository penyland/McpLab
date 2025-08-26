using McpCalculator;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<McpCalculatorTools>();

builder.Services.AddHttpClient();

var app = builder.Build();

app.MapMcp();

app.Run();
