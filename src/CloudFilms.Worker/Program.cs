using CloudFilms.Worker;

// Робочий процес без власних портів. Коректна зупинка за SIGTERM (Systemd/restart).
var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddEnvironmentVariables();

var required = new[] { "REDIS_ENDPOINT", "STORAGE_QUEUE_NAME" };
var missing = required.Where(name => string.IsNullOrEmpty(builder.Configuration[name])).ToList();
if (missing.Count > 0)
{
    throw new InvalidOperationException($"Missing environment variables: {string.Join(", ", missing)}");
}

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
await host.RunAsync();
