using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CloudFilms.Api.Tests;

/// <summary>
/// Хост справжнього Program.cs у середовищі Testing: User Secrets не читаються,
/// тести не ходять у SQL, Redis і TMDB.
/// </summary>
public sealed class CloudFilmsApiFactory : WebApplicationFactory<Program>
{
    private readonly string[] withoutRequired;

    // Без параметрів — як class fixture у xUnit; з параметрами — щоб забрати частину змінних у тесті старту.
    public CloudFilmsApiFactory()
        : this([])
    {
    }

    // Не public: xUnit вимагає рівно один публічний конструктор у class fixture.
    internal CloudFilmsApiFactory(params string[] withoutRequired)
    {
        this.withoutRequired = withoutRequired;
    }

    // Значення-заглушки обов'язкових змінних контракту §2 — перевіряється старт і відповіді, а не підключення.
    public static readonly IReadOnlyDictionary<string, string> PlaceholderSettings =
        new Dictionary<string, string>
        {
            ["SQL_CONNECTION_STRING"] = "Server=unused;Database=unused;User Id=unused;Password=unused;TrustServerCertificate=True",
            ["REDIS_ENDPOINT"] = "localhost:6379",
            ["TMDB_API_KEY"] = "testing",
        };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        foreach (var (name, value) in PlaceholderSettings.Where(setting => !withoutRequired.Contains(setting.Key)))
        {
            builder.UseSetting(name, value);
        }
    }
}
