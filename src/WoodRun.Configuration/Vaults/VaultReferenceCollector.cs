using System.Collections.Immutable;
using WoodRun.Configuration.Building;
using WoodRun.Configuration.Parsing;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Vaults;

internal static class VaultReferenceCollector
{
    private const string ReferencePrefix = "{vault://";
    private const char ReferenceSuffix = '}';

    public static bool IsReference(string value) =>
        value.StartsWith(ReferencePrefix, StringComparison.Ordinal) && value.EndsWith(ReferenceSuffix);

    public static ImmutableArray<VaultReference> Collect(ConfigurationTable table)
    {
        var references = ImmutableArray.CreateBuilder<VaultReference>();
        foreach (var property in table.Keys.Order(StringComparer.Ordinal).ToList())
        {
            if (PropertyDefinitions.For(property).Kind == PropertyKind.Array)
            {
                CollectFromList(table, property, references);
            }
            else if (ValueParser.Parse(table[property], PropertyKind.String) is StringValue text && IsReference(text.Value))
            {
                references.Add(new VaultReference(property, null, text.Value));
            }
        }

        return references.ToImmutable();
    }

    private static void CollectFromList(ConfigurationTable table, string property, ImmutableArray<VaultReference>.Builder references)
    {
        if (ValueParser.Parse(table[property], PropertyKind.Array) is not ListValue list)
        {
            return;
        }

        var found = false;
        for (var index = 0; index < list.Items.Length; index++)
        {
            if (IsReference(list.Items[index]))
            {
                references.Add(new VaultReference(property, index + 1, list.Items[index]));
                found = true;
            }
        }

        if (found)
        {
            table[property] = list;
        }
    }
}
