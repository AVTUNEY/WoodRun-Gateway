using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Behavior;

public sealed class CommentsTests
{
    [Fact]
    public void Load_StripsTrailingComments()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath);

        Assert.Equal("foo#bar", configuration.Database.Postgres.Password);
    }
}
