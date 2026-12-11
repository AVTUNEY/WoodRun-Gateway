using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Limits;

public sealed class PgConnectionPoolTests
{
    [Theory]
    [InlineData("pg_keepalive_timeout", -1, "pg_keepalive_timeout must be greater than 0")]
    [InlineData("pg_keepalive_timeout", 0.1, "pg_keepalive_timeout must be an integer greater than 0")]
    [InlineData("pg_pool_size", -1, "pg_pool_size must be greater than 0")]
    [InlineData("pg_pool_size", 0.1, "pg_pool_size must be an integer greater than 0")]
    [InlineData("pg_backlog", -1, "pg_backlog must be greater than 0")]
    [InlineData("pg_backlog", 0.1, "pg_backlog must be an integer greater than 0")]
    public void Load_RejectsInvalidPoolOptions(string property, double value, string error)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = value });

        Assert.Null(result.Configuration);
        Assert.Equal(error, result.Error);
    }
}
