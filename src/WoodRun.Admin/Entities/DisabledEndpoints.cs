namespace WoodRun.Admin.Entities;

internal static class DisabledEndpoints
{
    public static bool Matches(string[] segments) => segments switch
    {
        [EntityCatalog.Targets] => true,
        [EntityCatalog.Targets, _] => true,
        [EntityCatalog.Targets, _, "upstream"] => true,
        [EntityCatalog.Snis, _, "certificate"] => true,
        _ => false,
    };
}
