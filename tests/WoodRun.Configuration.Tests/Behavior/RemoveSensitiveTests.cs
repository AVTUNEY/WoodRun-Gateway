using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Behavior;

public sealed class RemoveSensitiveTests
{
    [Fact]
    public void ToRedactedValues_ReplacesSensitiveSettings()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_password"] = "hide_me" });

        var redacted = configuration.ToRedactedValues();

        Assert.NotEqual(new StringValue("hide_me"), redacted["pg_password"]);
    }

    [Fact]
    public void ToRedactedValues_ReplacesSensitiveVaultReferences()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["pg_password"] = "{vault://env/pg-password}",
            ["pg_database"] = "{vault://env/pg-database}",
        });

        var redacted = configuration.ToRedactedValues();

        Assert.Equal(new StringValue("******"), redacted["pg_password"]);
        Assert.Equal(new StringValue("{vault://env/pg-database}"), redacted["pg_database"]);
    }

    [Fact]
    public void ToRedactedValues_DoesNotInsertAPlaceholder_WhenThereIsNoValue()
    {
        var redacted = TestConfiguration.LoadValid().ToRedactedValues();

        Assert.False(redacted.ContainsKey("pg_password"));
    }
}
