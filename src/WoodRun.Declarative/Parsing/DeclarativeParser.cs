using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Declarative.Parsing;

internal static partial class DeclarativeParser
{
    private const string ExpectedObject = "expected an object";
    private const string FailedParsing = "failed parsing declarative configuration";

    public static UnserializeResult Unserialize(string contents, string? fileName)
    {
        ArgumentNullException.ThrowIfNull(contents);
        var triedOne = false;
        string? error = null;
        JsonObject? table = null;
        if (fileName is null || JsonFileName().IsMatch(fileName))
        {
            triedOne = true;
            (table, error) = ReadJson(contents);
        }

        if (table is null && (fileName is null || YamlFileName().IsMatch(fileName)))
        {
            triedOne = true;
            (table, error) = ReadYaml(contents);
        }

        if (table is null)
        {
            return UnserializeResult.Fail(triedOne
                ? FailedParsing + (error is null ? "" : ": " + error)
                : $"unknown file type: {fileName}. (Accepted types: json, yaml)");
        }

        return UnserializeResult.Ok(table, ConfigurationHash.Of(contents));
    }

    private static (JsonObject? Table, string? Error) ReadJson(string contents)
    {
        try
        {
            return AsTable(JsonNode.Parse(contents, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = true }));
        }
        catch (JsonException exception)
        {
            return (null, exception.Message);
        }
    }

    private static (JsonObject? Table, string? Error) ReadYaml(string contents)
    {
        var document = YamlReader.Read(contents);
        if (document.Error is not null)
        {
            return (null, document.Error);
        }

        var (table, error) = AsTable(document.Value);
        return (table, error ?? (table is null ? ExpectedObject : null));
    }

    private static (JsonObject? Table, string? Error) AsTable(JsonNode? node) => node switch
    {
        JsonObject table => (table, null),
        JsonArray { Count: 0 } => ([], null),
        JsonArray => (null, ExpectedObject),
        _ => (null, null),
    };

    [GeneratedRegex("json$")]
    private static partial Regex JsonFileName();

    [GeneratedRegex("ya?ml$")]
    private static partial Regex YamlFileName();
}
