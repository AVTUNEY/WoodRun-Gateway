using System.Text.RegularExpressions;
using WoodRun.Configuration.Listeners;

namespace WoodRun.Configuration.Validation;

internal sealed partial class IdentityCheck : IConfigurationCheck
{
    public void Check(ValidationContext context)
    {
        if (context.Values.GetString("node_id") is { } nodeId && !Uuid().IsMatch(nodeId))
        {
            context.AddError("node_id must be a valid UUID");
        }

        if (context.Values.GetString("database") == "cassandra")
        {
            context.AddError("Cassandra as a datastore for WoodRun is not supported in versions 3.4 and above. Please use Postgres.");
        }

        if (ListenerParser.IsOff(context.Values.GetList("admin_listen")) && !ListenerParser.IsOff(context.Values.GetList("admin_gui_listen")))
        {
            context.Warnings.Add("WoodRun Manager won't be functional because the Admin API is not listened on any interface");
        }
    }

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.IgnoreCase)]
    private static partial Regex Uuid();
}
