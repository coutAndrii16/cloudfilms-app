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

builder.Services.AddHealthChecks();
builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new { status = "ok", service = "CloudFilms.Api" }));

app.MapGet("/healthz", () => Results.Json(new { status = "ok" }));

// Розгортання зазвичай виконується за адресою http://+:8080 (ASPNETCORE_URLS).
app.Run();

// Позначення точки входу для WebApplicationFactory<Program> у tests/CloudFilms.Api.Tests.
public partial class Program;
