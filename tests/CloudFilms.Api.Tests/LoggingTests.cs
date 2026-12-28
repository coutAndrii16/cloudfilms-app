using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Xunit;

namespace CloudFilms.Api.Tests;

public class LoggingTests
{
    [Theory]
    [InlineData("Production", "json")]
    [InlineData("Staging", "json")]
    [InlineData("Testing", "json")]
    [InlineData("Development", null)]
    public async Task Console_formatter_depends_on_environment(string environment, string? expectedFormatter)
    {
        await using var factory = new CloudFilmsApiFactory()
            .WithWebHostBuilder(builder => builder.UseEnvironment(environment));

        await factory.CreateClient().GetAsync("/healthz");

        var formatter = factory.Services.GetRequiredService<IOptions<ConsoleLoggerOptions>>().Value.FormatterName;

        Assert.Equal(expectedFormatter, formatter);
    }
}
