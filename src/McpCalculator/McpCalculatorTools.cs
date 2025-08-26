using ModelContextProtocol.Server;
using System.ComponentModel;

namespace McpCalculator;

[McpServerToolType]
public class McpCalculatorTools
{
    [McpServerTool, Description("Adds two numbers")]
    public static string Add(
        [Description("The first number.")] int a,
        [Description("The second number.")] int b) => $"Sum {a + b}";

    [McpServerTool, Description("Subtracts two numbers")]
    public static string Subtract(
        [Description("The first number.")] int a,
        [Description("The second number.")] int b) => $"Difference {a - b}";
}
