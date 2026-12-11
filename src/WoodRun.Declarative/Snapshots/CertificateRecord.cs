using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Snapshots;

internal static class CertificateRecord
{
    private const string SnisField = "snis";
    private const string NameField = "name";

    public static JsonObject Prepare(JsonObject certificate)
    {
        if (certificate[SnisField] is not JsonArray snis || !snis.Any(static sni => sni is JsonObject))
        {
            return certificate;
        }

        var copy = certificate.DeepClone().AsObject();
        copy[SnisField] = new JsonArray([.. snis.Select(static sni => sni is JsonObject entity ? entity[NameField]?.DeepClone() : sni?.DeepClone())]);
        return copy;
    }
}
