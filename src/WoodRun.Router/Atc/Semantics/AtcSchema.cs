using System.Collections.Frozen;
using WoodRun.Router.Atc.Ast;

namespace WoodRun.Router.Atc.Semantics;

public sealed class AtcSchema
{
    private const string Wildcard = ".*";

    private readonly FrozenDictionary<string, AtcType> _fields;

    private AtcSchema(Dictionary<string, AtcType> fields) => _fields = fields.ToFrozenDictionary(StringComparer.Ordinal);

    public static AtcSchema Http { get; } = new(new Dictionary<string, AtcType>(StringComparer.Ordinal)
    {
        [AtcFields.Protocol] = AtcType.Text,
        [AtcFields.Sni] = AtcType.Text,
        [AtcFields.Method] = AtcType.Text,
        [AtcFields.Host] = AtcType.Text,
        [AtcFields.Path] = AtcType.Text,
        [AtcFields.PathSegmentsPrefix + "*"] = AtcType.Text,
        [AtcFields.HeadersPrefix + "*"] = AtcType.Text,
        [AtcFields.QueriesPrefix + "*"] = AtcType.Text,
        [AtcFields.SourcePort] = AtcType.Number,
        [AtcFields.DestinationPort] = AtcType.Number,
        [AtcFields.PathSegmentsLength] = AtcType.Number,
        [AtcFields.SourceIp] = AtcType.IpAddr,
        [AtcFields.DestinationIp] = AtcType.IpAddr,
    });

    public static AtcSchema Stream { get; } = new(new Dictionary<string, AtcType>(StringComparer.Ordinal)
    {
        [AtcFields.Protocol] = AtcType.Text,
        [AtcFields.Sni] = AtcType.Text,
        [AtcFields.SourcePort] = AtcType.Number,
        [AtcFields.DestinationPort] = AtcType.Number,
        [AtcFields.SourceIp] = AtcType.IpAddr,
        [AtcFields.DestinationIp] = AtcType.IpAddr,
    });

    public AtcType? TypeOf(string field)
    {
        if (_fields.TryGetValue(field, out var type))
        {
            return type;
        }

        var dot = field.LastIndexOf('.');
        return dot >= 0 && _fields.TryGetValue(field[..dot] + Wildcard, out var wildcard) ? wildcard : null;
    }
}
