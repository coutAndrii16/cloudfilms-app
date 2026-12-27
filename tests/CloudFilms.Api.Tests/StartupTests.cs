using Xunit;

namespace CloudFilms.Api.Tests;

public class StartupTests
{
    [Fact]
    public void Startup_fails_with_list_of_missing_variables()
    {
        using var factory = new CloudFilmsApiFactory("REDIS_ENDPOINT", "TMDB_API_KEY");

        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("REDIS_ENDPOINT", error.Message);
        Assert.Contains("TMDB_API_KEY", error.Message);
        Assert.DoesNotContain("SQL_CONNECTION_STRING", error.Message);
    }
}
