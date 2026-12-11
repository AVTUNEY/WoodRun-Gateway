using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Loader;

public sealed class OctothorpeTests
{
    [Fact]
    public void Load_StripsCommentsEndingSettings()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.ToStripPath);

        Assert.Equal("postgres", configuration.Database.Database);
        Assert.Equal("debug", configuration.Logs.Level);
    }

    [Fact]
    public void Load_OvercomesListDelimiterHandling()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.ToStripPath);

        Assert.False(configuration.Database.Postgres.Ssl);
        Assert.Contains("foobar", configuration.LoadedPlugins);
        Assert.Contains("hello-world", configuration.LoadedPlugins);
    }

    [Fact]
    public void Load_ParsesValuesContainingAnEscapedOctothorpe()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.ToStripPath);

        Assert.Equal("test#123", configuration.Database.Postgres.Password);
    }

    [Theory]
    [InlineData("test#123")]
    [InlineData("test#12#3")]
    [InlineData("test##12##3#")]
    public void Load_KeepsUnescapedOctothorpesInEnvironmentVariables(string password)
    {
        var environment = new FakeEnvironment().Set("WOODRUN_PG_PASSWORD", password);

        var configuration = TestConfiguration.LoadValid(environment: environment);

        Assert.Equal(password, configuration.Database.Postgres.Password);
    }

    [Theory]
    [InlineData("test#123")]
    [InlineData("test#12#3")]
    [InlineData("test##12##3#")]
    public void Load_KeepsUnescapedOctothorpesInCustomValues(string password)
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_password"] = password });

        Assert.Equal(password, configuration.Database.Postgres.Password);
    }
}
