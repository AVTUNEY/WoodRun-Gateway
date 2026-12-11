using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Limits;

public sealed class PgSemaphoreTests
{
    [Theory]
    [InlineData("pg_max_concurrent_queries", -1, "pg_max_concurrent_queries must be greater than 0")]
    [InlineData("pg_max_concurrent_queries", 0.1, "pg_max_concurrent_queries must be an integer greater than 0")]
    [InlineData("pg_semaphore_timeout", -1, "pg_semaphore_timeout must be greater than 0")]
    [InlineData("pg_semaphore_timeout", 0.1, "pg_semaphore_timeout must be an integer greater than 0")]
    public void Load_RejectsInvalidSemaphoreOptions(string property, double value, string error)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = value });

        Assert.Null(result.Configuration);
        Assert.Equal(error, result.Error);
    }
}
