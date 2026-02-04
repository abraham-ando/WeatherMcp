using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using System.ClientModel;
using Microsoft.Extensions.Configuration;

// Build the configuration
IConfiguration config = new ConfigurationBuilder()
    .AddUserSecrets<Program>() // Searches the assembly for the UserSecretsId
    .Build();

Console.WriteLine("🌤️ Weather MCP Client");
Console.WriteLine("=".PadRight(40, '='));

// Configure your Azure OpenAI endpoint here
var azureOpenAIEndpoint = config["AZURE_OPENAI_ENDPOINT"]
    ?? "https://your-resource.openai.azure.com/";
var deploymentName = config["AZURE_OPENAI_DEPLOYMENT"]
    ?? "Phi-4";
var azureOpenAIApiKey = config["AZURE_OPENAI_API_KEY"] ?? string.Empty;

IChatClient client;

try
{
    client = new ChatClientBuilder(
            new AzureOpenAIClient(new Uri(azureOpenAIEndpoint), new ApiKeyCredential(azureOpenAIApiKey))
                .GetChatClient(deploymentName).AsIChatClient())
        .UseFunctionInvocation()
        .Build();
}
catch (Exception ex)
{
    Console.WriteLine($"⚠️ Could not connect to Azure OpenAI: {ex.Message}");
    Console.WriteLine("Running in tool-listing mode only...\n");
    client = null!;
}

// Create the MCP client - connects to the Weather MCP Server
Console.WriteLine("Connecting to Weather MCP Server...");

var mcpServerPath = args.Length > 0
    ? args[0]
    : Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "WeatherMcp.Server", "WeatherMcp.Server.csproj");

McpClient mcpClient;

try
{
    mcpClient = await McpClient.CreateAsync(
       new StdioClientTransport(new()
       {
           Command = "dotnet",
           Arguments = ["run", "--project", mcpServerPath],
           Name = "Weather MCP Server",
       }));

    Console.WriteLine("✅ Connected to Weather MCP Server\n");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Failed to connect to MCP Server: {ex.Message}");
    Console.WriteLine("Make sure the WeatherMcp.Server project is built.");
    return;
}

// List available tools
Console.WriteLine("📋 Available Weather Tools:");
Console.WriteLine("-".PadRight(40, '-'));

IList<McpClientTool> tools = await mcpClient.ListToolsAsync();
foreach (McpClientTool tool in tools)
{
    Console.WriteLine($"  • {tool.Name}: {tool.Description}");
}
Console.WriteLine();

if (client == null)
{
    Console.WriteLine("Press any key to exit...");
    Console.ReadKey();
    return;
}

// Conversational loop
Console.WriteLine("💬 Chat with the Weather Assistant (type 'exit' to quit):");
Console.WriteLine("-".PadRight(40, '-'));

List<ChatMessage> messages =
[
    new(ChatRole.System, """
        You are a helpful weather assistant. Use the available weather tools to answer 
        questions about weather conditions, forecasts, and comparisons between cities.
        Be friendly and provide helpful information about weather conditions.
        """)
];

while (true)
{
    Console.Write("\n🗣️ You: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("👋 Goodbye!");
        break;
    }

    messages.Add(new(ChatRole.User, input));

    Console.Write("\n🤖 Assistant: ");

    try
    {
        List<ChatResponseUpdate> updates = [];
        await foreach (ChatResponseUpdate update in client
            .GetStreamingResponseAsync(messages, new ChatOptions()))
        {
            Console.Write(update);
            updates.Add(update);
        }
        Console.WriteLine();

        messages.AddMessages(updates);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\n❌ Error: {ex.Message}");
    }
}

await mcpClient.DisposeAsync();