using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Auth.Acl;

internal sealed class AclPlugin(AclConfig config, ConsumerGroups consumerGroups) : IPluginHandler, IAccessPhase
{
    private const string ConsumerGroupsHeader = "X-Consumer-Groups";
    private const string AuthenticatedGroupsHeader = "X-Authenticated-Groups";
    private const string AuthenticatedGroupsKey = "authenticated_groups";
    private const string Forbidden = "You cannot consume this service";

    private readonly bool _deny = config.Deny is { Count: > 0 };
    private readonly HashSet<string> _groups = new(config.Deny is { Count: > 0 } deny ? deny : config.Allow ?? [], StringComparer.Ordinal);

    public ValueTask AccessAsync(PluginContext context)
    {
        var consumerId = context.Client.Consumer?.Id ?? context.Client.Credential?.ConsumerId;
        var credential = context.Client.Credential;
        var authenticated = consumerId is null || credential is null || config.AlwaysUseAuthenticatedGroups ? AuthenticatedGroups(context) : null;
        if (authenticated is not null)
        {
            Apply(context, Blocked(authenticated), AuthenticatedGroupsHeader);
            return ValueTask.CompletedTask;
        }

        if (consumerId is null || (consumerGroups.For(consumerId) is not { } groups && !_deny))
        {
            context.Response.Error(credential is null ? 401 : 403, credential is null ? null : Forbidden);
            return ValueTask.CompletedTask;
        }

        Apply(context, Blocked(consumerGroups.For(consumerId) ?? []), ConsumerGroupsHeader);
        return ValueTask.CompletedTask;
    }

    private string? Blocked(IReadOnlyList<string> groups)
    {
        var inGroup = groups.Any(_groups.Contains);
        if (_deny == inGroup)
        {
            return null;
        }

        return config.HideGroupsHeader ? "" : string.Join(", ", groups);
    }

    private void Apply(PluginContext context, string? header, string headerName)
    {
        if (header is null)
        {
            context.Response.Error(403, Forbidden);
            return;
        }

        if (!config.HideGroupsHeader)
        {
            context.ServiceRequest.SetHeader(headerName, header);
        }
    }

    private static IReadOnlyList<string>? AuthenticatedGroups(PluginContext context) =>
        context.Shared.TryGetValue(AuthenticatedGroupsKey, out var groups) ? groups as IReadOnlyList<string> : null;
}
