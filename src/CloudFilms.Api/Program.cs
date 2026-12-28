using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Конфігурація виключно із змінних середовища (контракт §2).
// Локально — User Secrets, у контейнері — змінні оточення, в хмарі — Key Vault через Managed Identity.
builder.Configuration
    .AddEnvironmentVariables();

// Перевірка обов'язкових змінних при старті (однаково локально і в хмарі)
var required = new[] { "SQL_CONNECTION_STRING", "REDIS_ENDPOINT", "TMDB_API_KEY" };
var missing = required.Where(name => string.IsNullOrEmpty(builder.Configuration[name])).ToList();
if (missing.Count > 0)
{
    throw new InvalidOperationException($"Missing environment variables: {string.Join(", ", missing)}");
}

// Логи — JSON у stdout поза Development; у Development — текстові, як звикла людина (ADR-0009).
// Один запис — один рядок (так їх читають збирачі логів), час UTC у ISO 8601, зі scope запиту (RequestId).
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.AddJsonConsole(options =>
    {
        options.JsonWriterOptions = new JsonWriterOptions { Indented = false };
        options.TimestampFormat = "O";
        options.UseUtcTimestamp = true;
        options.IncludeScopes = true;
    });
}

builder.Services.AddHealthChecks();
builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new { status = "ok", service = "CloudFilms.Api" }));

app.MapGet("/healthz", () => Results.Json(new { status = "ok" }));

// Розгортання зазвичай виконується за адресою http://+:8080 (ASPNETCORE_URLS).
// За SIGTERM хост сам припиняє брати нові запити, дає поточним завершитися (до HostOptions.ShutdownTimeout,
// за замовчуванням 30 с) і лише потім звільняє сервіси — разом із ними закриваються підключення до БД.
app.Run();

// Позначення точки входу для WebApplicationFactory<Program> у tests/CloudFilms.Api.Tests.
public partial class Program;
