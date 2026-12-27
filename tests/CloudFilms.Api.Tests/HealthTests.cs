using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CloudFilms.Api.Tests;

public class HealthTests(CloudFilmsApiFactory factory) : IClassFixture<CloudFilmsApiFactory>
{
    [Fact]
    public async Task Root_returns_ok()
    {
        var response = await factory.CreateClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", body.GetProperty("status").GetString());
        Assert.Equal("CloudFilms.Api", body.GetProperty("service").GetString());
    }

    [Fact]
    public async Task Healthz_returns_ok_without_database()
    {
        var response = await factory.CreateClient().GetAsync("/healthz");

        // Контракт §4: 200 {"status":"ok"} без звертання до БД.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", body.GetProperty("status").GetString());
    }
}
