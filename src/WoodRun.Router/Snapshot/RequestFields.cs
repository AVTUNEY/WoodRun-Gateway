using System.Text;
using WoodRun.Router.Atc.Runtime;
using WoodRun.Router.Atc.Semantics;
using WoodRun.Router.Transform;

namespace WoodRun.Router.Snapshot;

internal sealed class RequestFields(RouteRequest request)
{
    private readonly (string? Host, long? Port) _host = HostPort.Split(request.Host);
    private string[]? _segments;

    public string? HostName => _host.Host;

    public void Fill(IReadOnlyList<string> fields, AtcContext context)
    {
        foreach (var field in fields)
        {
            Add(field, context);
        }
    }

    public string CacheKey(IReadOnlyList<string> fields)
    {
        var builder = new StringBuilder(request.Scheme).Append('|');
        foreach (var field in fields)
        {
            if (field == AtcFields.Protocol)
            {
                continue;
            }

            var values = TextValues(field);
            builder.Append(values.Count switch
            {
                0 => "",
                1 => values[0],
                _ => string.Join(',', values.Order(StringComparer.Ordinal)),
            }).Append('|');
        }

        return builder.ToString();
    }

    private void Add(string field, AtcContext context)
    {
        switch (field)
        {
            case AtcFields.SourceIp when request.SourceIp is { } source:
                context.Add(field, AtcValue.FromAddress(source));
                return;
            case AtcFields.DestinationIp when request.DestinationIp is { } destination:
                context.Add(field, AtcValue.FromAddress(destination));
                return;
            case AtcFields.SourcePort when request.SourcePort is { } sourcePort:
                context.Add(field, AtcValue.FromNumber(sourcePort));
                return;
            case AtcFields.DestinationPort when DestinationPort() is { } port:
                context.Add(field, AtcValue.FromNumber(port));
                return;
            case AtcFields.PathSegmentsLength:
                context.Add(field, AtcValue.FromNumber(Segments().Length));
                return;
        }

        foreach (var value in TextValues(field))
        {
            context.Add(field, AtcValue.FromText(value));
        }
    }

    private long? DestinationPort() => _host.Port ?? request.DestinationPort;

    private string[] Segments() => _segments ??= PathSegments.Split(request.Uri);

    private IReadOnlyList<string> TextValues(string field) => field switch
    {
        AtcFields.Method => [request.Method],
        AtcFields.Path => [request.Uri],
        AtcFields.Host => Single(_host.Host),
        AtcFields.Protocol => [request.Scheme],
        AtcFields.Sni => Single(request.Sni),
        AtcFields.SourceIp => Single(request.SourceIp?.ToString()),
        AtcFields.DestinationIp => Single(request.DestinationIp?.ToString()),
        AtcFields.SourcePort => Single(request.SourcePort?.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        AtcFields.DestinationPort => Single(DestinationPort()?.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        AtcFields.PathSegmentsLength => [Segments().Length.ToString(System.Globalization.CultureInfo.InvariantCulture)],
        _ when field.StartsWith(AtcFields.HeadersPrefix, StringComparison.Ordinal) => Lookup(request.Headers, field[AtcFields.HeadersPrefix.Length..]),
        _ when field.StartsWith(AtcFields.QueriesPrefix, StringComparison.Ordinal) => Query(field[AtcFields.QueriesPrefix.Length..]),
        _ when field.StartsWith(AtcFields.PathSegmentsPrefix, StringComparison.Ordinal) => Single(PathSegments.Range(Segments(), field[AtcFields.PathSegmentsPrefix.Length..])),
        _ => [],
    };

    private static IReadOnlyList<string> Single(string? value) => value is null ? [] : [value];

    private IReadOnlyList<string> Query(string name) =>
        request.Queries is not null && request.Queries.TryGetValue(name, out var found) ? found : [];

    private static IReadOnlyList<string> Lookup(IReadOnlyDictionary<string, IReadOnlyList<string>>? values, string name) =>
        values is not null && values.TryGetValue(RouteRequest.HeaderKey(name), out var found) ? found : [];
}
