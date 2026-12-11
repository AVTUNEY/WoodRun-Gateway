using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.WoodRunSpecific;

public sealed class LuaErrorInputTests
{
    [Theory]
    [InlineData("pg_max_concurrent_queries")]
    [InlineData("worker_state_update_frequency")]
    [InlineData("cluster_max_payload")]
    [InlineData("lua_max_req_headers")]
    public void Load_RejectsANonNumericValueForACheckedNumber(string property)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = "abc" });

        Assert.Equal(property + " is not a number: 'abc'", result.Error);
    }

    [Fact]
    public void Load_LeavesAnUncheckedNonNumericNumberUnset()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_port"] = "abc" });

        Assert.Null(configuration.Database.Postgres.Port);
    }

    [Fact]
    public void Load_RejectsAnAdminGuiUrlWithoutScheme()
    {
        var result = TestConfiguration.Load(overrides: new() { ["admin_gui_url"] = "localhost:8002" });

        Assert.Equal("admin_gui_url is invalid: localhost:8002", result.Error);
    }
}
