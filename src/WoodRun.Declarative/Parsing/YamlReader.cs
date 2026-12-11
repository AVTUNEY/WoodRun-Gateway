using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Declarative.Lua;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace WoodRun.Declarative.Parsing;

internal static class YamlReader
{
    private const string MergeKey = "<<";
    private const string MergeTag = "tag:yaml.org,2002:merge";
    private const string WhilePrefix = "While ";
    private const string ContextSeparator = ", ";

    public static ParsedDocument Read(string text)
    {
        var stream = new YamlStream();
        try
        {
            stream.Load(new StringReader(text));
            return stream.Documents.Count == 0
                ? ParsedDocument.Empty
                : ParsedDocument.Of(Convert(stream.Documents[0].RootNode));
        }
        catch (YamlException exception)
        {
            return ParsedDocument.Fail(Describe(exception));
        }
    }

    private static JsonNode? Convert(YamlNode node) => node switch
    {
        YamlScalarNode scalar => ConvertScalar(scalar),
        YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(Convert)]),
        YamlMappingNode mapping => ConvertMapping(mapping),
        _ => null,
    };

    private static JsonNode? ConvertScalar(YamlScalarNode scalar)
    {
        var text = scalar.Value ?? "";
        if (!scalar.Tag.IsEmpty && !scalar.Tag.IsNonSpecific)
        {
            var tag = scalar.Tag.Value;
            return YamlScalars.Explicit(tag, text) is { } tagged
                ? tagged.Value
                : throw new YamlException(scalar.Start, scalar.End, $"invalid '{tag}' value: '{text}'");
        }

        return scalar.Style == YamlDotNet.Core.ScalarStyle.Plain
            ? YamlScalars.Implicit(text).Value
            : JsonValue.Create(text);
    }

    private static JsonObject ConvertMapping(YamlMappingNode mapping)
    {
        var table = new JsonObject();
        foreach (var (keyNode, valueNode) in mapping.Children)
        {
            if (IsMerge(keyNode))
            {
                Merge(table, valueNode);
                continue;
            }

            table[KeyText(keyNode)] = Convert(valueNode);
        }

        return table;
    }

    private static bool IsMerge(YamlNode key) =>
        key is YamlScalarNode { Value: MergeKey, Style: YamlDotNet.Core.ScalarStyle.Plain } || (!key.Tag.IsEmpty && !key.Tag.IsNonSpecific && key.Tag.Value == MergeTag);

    private static void Merge(JsonObject table, YamlNode source)
    {
        var sources = source switch
        {
            YamlMappingNode mapping => [mapping],
            YamlSequenceNode sequence => sequence.Children.Select(child => child as YamlMappingNode
                ?? throw new YamlException(child.Start, child.End, $"invalid '{MergeKey}' sequence element")).ToList(),
            _ => throw new YamlException(source.Start, source.End, $"invalid '{MergeKey}' merge event"),
        };
        foreach (var mapping in sources)
        {
            foreach (var (key, value) in ConvertMapping(mapping).ToList())
            {
                if (!table.ContainsKey(key))
                {
                    table[key] = value?.DeepClone();
                }
            }
        }
    }

    private static string KeyText(YamlNode key) => key is YamlScalarNode ? LuaText.ToText(Convert(key)) : "table";

    private static string Describe(YamlException exception)
    {
        var message = exception.InnerException is YamlException inner ? inner.Message : exception.Message;
        var problem = message.TrimEnd('.');
        var separator = problem.IndexOf(ContextSeparator, StringComparison.Ordinal);
        if (problem.StartsWith(WhilePrefix, StringComparison.Ordinal) && separator > 0)
        {
            problem = problem[(separator + ContextSeparator.Length)..];
        }

        var mark = exception.Start;
        return string.Create(CultureInfo.InvariantCulture, $"{mark.Line}:{mark.Column}: {problem}");
    }
}
