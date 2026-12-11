namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class GrpcFixtureFiles
{
    public static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "GrpcFixtures", name);
}
