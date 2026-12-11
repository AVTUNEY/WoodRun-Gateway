using WoodRun.Pdk.Aws;

namespace WoodRun.Pdk.Tests.Aws;

internal static class AwsEnvironments
{
    public static AwsEnvironment With(IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, string>? files = null) =>
        new(name => variables.GetValueOrDefault(name), path => files?.GetValueOrDefault(path));
}
