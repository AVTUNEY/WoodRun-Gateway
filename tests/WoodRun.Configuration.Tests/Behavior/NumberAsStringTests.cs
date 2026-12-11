using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Behavior;

public sealed class NumberAsStringTests
{
    [Fact]
    public void Load_ForcesANumericPasswordToAString()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_password"] = 123456 });

        Assert.Equal("123456", configuration.Database.Postgres.Password);
    }
}
