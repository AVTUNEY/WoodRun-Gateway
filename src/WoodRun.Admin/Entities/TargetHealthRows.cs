using System.Text.Json.Nodes;

namespace WoodRun.Admin.Entities;

internal static class TargetHealthRows
{
    private const string HealthField = "health";
    private const string DataField = "data";
    private const string DnsError = "DNS_ERROR";
    private const string Healthy = "HEALTHY";
    private const string Unhealthy = "UNHEALTHY";
    private const string HealthchecksOff = "HEALTHCHECKS_OFF";

    public static JsonObject Annotate(JsonObject target, JsonObject? health)
    {
        if (health is null)
        {
            return target;
        }

        var info = health[target["target"]?.GetValue<string>() ?? ""] as JsonObject;
        target[HealthField] = info?["addresses"] is JsonArray { Count: > 0 } addresses ? Status(addresses) : DnsError;
        if (info is not null)
        {
            target[DataField] = info.DeepClone();
        }

        return target;
    }

    private static string Status(JsonArray addresses)
    {
        var status = HealthchecksOff;
        foreach (var address in addresses)
        {
            var health = address?[HealthField]?.GetValue<string>();
            if (health == Healthy)
            {
                return Healthy;
            }

            if (health == Unhealthy)
            {
                status = Unhealthy;
            }
        }

        return status;
    }
}
