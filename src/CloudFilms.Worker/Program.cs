using System.Text.Json;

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

// Логи — JSON у stdout поза Development; у Development — текстові, як звикла людина (ADR-0009).
// Один запис — один рядок (так їх читають збирачі логів), час UTC у ISO 8601.
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.AddJsonConsole(options =>
    {
        options.JsonWriterOptions = new JsonWriterOptions { Indented = false };
        options.TimestampFormat = "O";
        options.UseUtcTimestamp = true;
    });
}

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
await host.RunAsync();
