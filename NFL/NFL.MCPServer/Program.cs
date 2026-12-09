using ModelContextProtocol.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration["AllowedHosts"] = "127.0.0.1;localhost";

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

app.MapMcp("/mcp");

app.Run("http://127.0.0.1:5080");