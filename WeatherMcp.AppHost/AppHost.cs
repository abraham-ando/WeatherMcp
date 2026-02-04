var builder = DistributedApplication.CreateBuilder(args);

// Add the Weather MCP Server as a project resource
var weatherServer = builder.AddProject<Projects.WeatherMcp_Server>("weather-mcp-server")
    .WithExternalHttpEndpoints();

builder.Build().Run();