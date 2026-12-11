namespace WoodRun.Plugins.Auth.Acl;

internal sealed record AclConfig
{
    public IReadOnlyList<string>? Allow { get; init; }

    public IReadOnlyList<string>? Deny { get; init; }

    public bool HideGroupsHeader { get; init; }

    public bool AlwaysUseAuthenticatedGroups { get; init; }
}
