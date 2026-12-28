using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace CloudFilms.Api.Tests;

public sealed class JsonConsoleOutputTests
{
    // Контракт §5 і ADR-0009: у Production логи — JSON, один запис на рядок.
    // Перехоплюємо справжній Console.Out: хіст у середовищі Production пише туди
    // тими самими форматувальниками, що й у контейнері.
    [Fact]
    public async Task Api_writes_json_log_records_to_console_in_production()
    {
        var originalOut = Console.Out;
        var captured = new StringWriter();
        Console.SetOut(captured);
        try
        {
            await using var factory = new CloudFilmsApiFactory()
                .WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

            using var client = factory.CreateClient();
            using var response = await client.GetAsync("/healthz");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        // Консольний логер викидає записи з фонового потоку; після DisposeAsync хоста черга спорожніла.
        var lines = captured.ToString()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.NotEmpty(lines);

        var records = 0;
        foreach (var line in lines)
        {
            using var record = JsonDocument.Parse(line);

            var root = record.RootElement;
            Assert.Equal(JsonValueKind.Object, root.ValueKind);

            var timestamp = root.GetProperty("Timestamp").GetString() ?? string.Empty;
            Assert.True(timestamp.EndsWith("Z") || timestamp.EndsWith("+00:00"), $"timestamp: {timestamp}");

            Assert.False(string.IsNullOrEmpty(root.GetProperty("LogLevel").GetString()));
            Assert.False(string.IsNullOrEmpty(root.GetProperty("Category").GetString()));
            Assert.True(root.TryGetProperty("Message", out _));
            records++;
        }

        Assert.True(records > 0);
    }
}
