namespace WoodRun.Plugins.Serverless.AzureFunctions;

internal static class AzureFunctionsPath
{
    public static string Build(string? routePrefix, string functionName)
    {
        var prefix = routePrefix?.Trim('/') ?? "";
        var path = prefix.Length == 0 ? "" : "/" + prefix;
        return path + "/" + functionName.Trim('/');
    }
}
