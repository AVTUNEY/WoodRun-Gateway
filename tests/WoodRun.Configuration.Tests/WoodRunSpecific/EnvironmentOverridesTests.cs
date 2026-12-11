using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.WoodRunSpecific;

public sealed class EnvironmentOverridesTests
{
    [Fact]
    public void Load_EnvironmentTakesPrecedenceOverTheFile()
    {
        var environment = new FakeEnvironment().Set("WOODRUN_PG_DATABASE", "from_environment");

        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath, environment: environment);

        Assert.Equal("from_environment", configuration.Database.Postgres.Database);
    }

    [Fact]
    public void Load_CustomValuesTakePrecedenceOverTheEnvironment()
    {
        var environment = new FakeEnvironment().Set("WOODRUN_PG_DATABASE", "from_environment");

        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_database"] = "from_custom" }, environment: environment);

        Assert.Equal("from_custom", configuration.Database.Postgres.Database);
    }

    [Fact]
    public void Load_IgnoresVariablesWithoutTheWoodRunPrefix()
    {
        var environment = new FakeEnvironment().Set("GATEWAY_PG_DATABASE", "from_reference");

        var configuration = TestConfiguration.LoadValid(environment: environment);

        Assert.Equal("woodrun", configuration.Database.Postgres.Database);
    }

    [Fact]
    public void Load_ReadsPrefixBasedDirectivesFromTheEnvironment()
    {
        var environment = new FakeEnvironment().Set("WOODRUN_NGINX_HTTP_MAX_PENDING_TIMERS", "2048");

        var configuration = TestConfiguration.LoadValid(environment: environment);

        Assert.True(configuration.HasDirective("nginx_http_directives", "max_pending_timers", "2048"));
        Assert.Contains("ignored: nginx_http_max_pending_timers (nginx-specific)", configuration.Warnings);
    }

    [Fact]
    public void Load_ParsesEnvironmentValuesWithTheirPropertyType()
    {
        var environment = new FakeEnvironment()
            .Set("WOODRUN_PG_PORT", "6543")
            .Set("WOODRUN_PG_SSL", "on")
            .Set("WOODRUN_TRUSTED_IPS", "10.0.0.0/8, ::1");

        var configuration = TestConfiguration.LoadValid(environment: environment);

        Assert.Equal(6543, configuration.Database.Postgres.Port);
        Assert.True(configuration.Database.Postgres.Ssl);
        Assert.Equal(["10.0.0.0/8", "::1"], configuration.Proxy.TrustedIps);
    }
}
