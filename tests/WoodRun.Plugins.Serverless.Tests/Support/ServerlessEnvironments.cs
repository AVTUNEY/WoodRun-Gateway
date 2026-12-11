using WoodRun.Pdk.Aws;

namespace WoodRun.Plugins.Serverless.Tests.Support;

internal static class ServerlessEnvironments
{
    public static AwsEnvironment Empty { get; } = With(new Dictionary<string, string>());

    public static AwsEnvironment With(IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, string>? files = null) =>
        new(name => variables.GetValueOrDefault(name), path => files?.GetValueOrDefault(path));
}
