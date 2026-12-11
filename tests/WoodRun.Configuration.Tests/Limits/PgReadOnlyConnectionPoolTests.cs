using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Limits;

public sealed class PgReadOnlyConnectionPoolTests
{
    [Theory]
    [InlineData("pg_ro_keepalive_timeout", -1, "pg_ro_keepalive_timeout must be greater than 0")]
    [InlineData("pg_ro_keepalive_timeout", 0.1, "pg_ro_keepalive_timeout must be an integer greater than 0")]
    [InlineData("pg_ro_pool_size", -1, "pg_ro_pool_size must be greater than 0")]
    [InlineData("pg_ro_pool_size", 0.1, "pg_ro_pool_size must be an integer greater than 0")]
    [InlineData("pg_ro_backlog", -1, "pg_ro_backlog must be greater than 0")]
    [InlineData("pg_ro_backlog", 0.1, "pg_ro_backlog must be an integer greater than 0")]
    public void Load_RejectsInvalidReadOnlyPoolOptions(string property, double value, string error)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = value });

        Assert.Null(result.Configuration);
        Assert.Equal(error, result.Error);
    }
}
