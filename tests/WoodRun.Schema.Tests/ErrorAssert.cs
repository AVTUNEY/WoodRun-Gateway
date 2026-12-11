namespace WoodRun.Schema.Tests;

internal static class ErrorAssert
{
    public static void Equal(string expectedJson, ErrorTree? actual)
    {
        Assert.NotNull(actual);
        TestJson.Equal(expectedJson, actual.ToJson());
    }

    public static void Equal(string expectedJson, ValidationResult result)
    {
        Assert.False(result.IsValid);
        Equal(expectedJson, result.Errors);
    }

    public static void Valid(ValidationResult result) =>
        Assert.True(result.IsValid, result.Errors?.ToJson().ToJsonString());

    public static void Invalid(ValidationResult result) => Assert.False(result.IsValid);
}
