namespace WoodRun.Architecture.Tests;

public static class AllowedDependencies
{
    private const string Core = "WoodRun.Core";
    private const string Schema = "WoodRun.Schema";
    private const string Configuration = "WoodRun.Configuration";
    private const string Declarative = "WoodRun.Declarative";
    private const string Router = "WoodRun.Router";
    private const string Balancer = "WoodRun.Balancer";
    private const string Pdk = "WoodRun.Pdk";
    private const string Proxy = "WoodRun.Proxy";
    private const string Postgres = "WoodRun.Data.Postgres";
    private const string Admin = "WoodRun.Admin";
    private const string Clustering = "WoodRun.Clustering";
    private const string Cli = "WoodRun.Cli";
    private const string Host = "WoodRun.Host";
    private const string Llm = "WoodRun.Llm";
    private const string AiPlugins = "WoodRun.Plugins.Ai";

    public const string PluginProjectPrefix = "WoodRun.Plugins.";

    public static IReadOnlyCollection<string> AspNetFree { get; } =
        [Core, Schema, Configuration, Declarative, Router, Balancer, Postgres, Cli];

    private static readonly Dictionary<string, string[]> _rules = new()
    {
        [Core] = [],
        [Schema] = [Core],
        [Configuration] = [Core, Schema],
        [Declarative] = [Core, Schema],
        [Router] = [Core],
        [Balancer] = [Core],
        [Pdk] = [Core, Schema],
        [Proxy] = [Core, Pdk, Router, Balancer],
        [Postgres] = [Core, Schema, Declarative],
        [Admin] = [Core, Schema, Declarative, Postgres],
        [Clustering] = [Core, Schema, Declarative],
        [Cli] = [Core, Configuration, Declarative, Postgres, Router, Schema],
        [Llm] = [Core, Schema, Pdk],
    };

    private static readonly string[] _pluginRules = [Core, Schema, Pdk];

    public static bool IsKnown(string project) =>
        project == Host || _rules.ContainsKey(project) || IsPluginGroup(project);

    public static bool Allows(string project, string reference)
    {
        if (project == Host)
        {
            return true;
        }

        if (IsPluginGroup(project))
        {
            return _pluginRules.Contains(reference) || (project == AiPlugins && reference == Llm);
        }

        return _rules.TryGetValue(project, out var allowed) && allowed.Contains(reference);
    }

    public static bool IsPluginGroup(string project) =>
        project.StartsWith(PluginProjectPrefix, StringComparison.Ordinal);
}
