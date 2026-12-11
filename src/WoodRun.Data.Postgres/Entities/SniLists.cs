using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

internal sealed class SniLists(IEntityDao snis)
{
    public const string SnisField = "snis";

    private const string NameField = "name";
    private const string CertificateField = "certificate";
    private const string IdField = "id";
    private const int ReadBatchSize = 1000;

    public static (List<string>? Names, DaoError? Error) Parse(JsonNode? input, bool present)
    {
        if (!present)
        {
            return (null, null);
        }

        var names = input is JsonArray array ? array.Select(Text).ToList() : [];
        var duplicate = names.GroupBy(static name => name, StringComparer.Ordinal).FirstOrDefault(static group => group.Count() > 1);
        if (duplicate is not null)
        {
            return (null, Violations.Of(SnisField, duplicate.Key + " is duplicated"));
        }

        names.Sort(StringComparer.Ordinal);
        return (names, null);
    }

    public static JsonArray ToArray(IEnumerable<string> names) => [.. names.Select(static name => (JsonNode?)JsonValue.Create(name))];

    public async Task<DaoError?> CheckIsNewAsync(IReadOnlyList<string> names, string? certificateId, CancellationToken cancellationToken)
    {
        foreach (var name in names)
        {
            var found = await snis.SelectByFieldAsync(NameField, name, DaoOptions.Default, cancellationToken);
            if (found.Error is { } error)
            {
                return error;
            }

            if (found.Value is { } row && IdOf(row[CertificateField]) is var owner && owner != certificateId)
            {
                return Violations.Of(SnisField, $"{name} already associated with existing certificate '{owner}'");
            }
        }

        return null;
    }

    public async Task<DaoError?> InsertListAsync(string certificateId, IEnumerable<string> names, CancellationToken cancellationToken)
    {
        foreach (var name in names)
        {
            var sni = new JsonObject { [NameField] = name, [CertificateField] = new JsonObject { [IdField] = certificateId } };
            if ((await snis.InsertAsync(sni, DaoOptions.Default, cancellationToken)).Error is { } error)
            {
                return error;
            }
        }

        return null;
    }

    public async Task<DaoError?> DeleteListAsync(IEnumerable<string> names, CancellationToken cancellationToken)
    {
        DaoError? first = null;
        foreach (var name in names)
        {
            first ??= (await snis.DeleteByFieldAsync(NameField, name, DaoOptions.Default, cancellationToken)).Error;
        }

        return first;
    }

    public async Task<DataResult<List<string>>> ListForCertificateAsync(string certificateId, CancellationToken cancellationToken)
    {
        var names = new List<string>();
        var key = new JsonObject { [IdField] = certificateId };
        string? offset = null;
        do
        {
            var page = await snis.PageAsync(ReadBatchSize, offset, DaoOptions.Default, cancellationToken, CertificateField, key);
            if (page.Error is { } error)
            {
                return DataResults.Fail<List<string>>(error);
            }

            names.AddRange(page.Value!.Entities.Select(static sni => Text(sni[NameField])));
            offset = page.Value.Offset;
        }
        while (offset is not null);

        names.Sort(StringComparer.Ordinal);
        return DataResults.Ok(names);
    }

    public async Task<DaoError?> UpdateListAsync(string certificateId, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        var current = await ListForCertificateAsync(certificateId, cancellationToken);
        if (current.Error is { } error)
        {
            return error;
        }

        var removed = current.Value!.Except(names, StringComparer.Ordinal).ToList();
        var added = names.Except(current.Value!, StringComparer.Ordinal).ToList();
        if (await InsertListAsync(certificateId, added, cancellationToken) is { } insertError)
        {
            return insertError;
        }

        await DeleteListAsync(removed, cancellationToken);
        return null;
    }

    private static string? IdOf(JsonNode? reference) =>
        reference is JsonObject key && key[IdField] is JsonValue value && value.TryGetValue<string>(out var id) ? id : null;

    private static string Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : node?.ToJsonString() ?? "";
}
