using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Declarative.Lua;
using WoodRun.Declarative.Parsing;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace WoodRun.Declarative.Export;

internal static class YamlWriter
{
    private const string NullText = "~";
    private const char NewLine = '\n';

    public static string Write(JsonNode root)
    {
        var output = new StringWriter();
        var emitter = new Emitter(output);
        emitter.Emit(new StreamStart());
        emitter.Emit(new DocumentStart(null, null, isImplicit: true));
        WriteNode(emitter, root);
        emitter.Emit(new DocumentEnd(isImplicit: true));
        emitter.Emit(new StreamEnd());
        return output.ToString();
    }

    private static void WriteNode(IEmitter emitter, JsonNode? node)
    {
        switch (node)
        {
            case JsonObject table:
                emitter.Emit(new MappingStart(AnchorName.Empty, TagName.Empty, isImplicit: true, table.Count == 0 ? MappingStyle.Flow : MappingStyle.Block));
                foreach (var (key, value) in table)
                {
                    WriteString(emitter, key);
                    WriteNode(emitter, value);
                }

                emitter.Emit(new MappingEnd());
                break;
            case JsonArray { Count: 0 }:
                WriteNode(emitter, new JsonObject());
                break;
            case JsonArray array:
                emitter.Emit(new SequenceStart(AnchorName.Empty, TagName.Empty, isImplicit: true, SequenceStyle.Block));
                foreach (var item in array)
                {
                    WriteNode(emitter, item);
                }

                emitter.Emit(new SequenceEnd());
                break;
            default:
                WriteScalar(emitter, node as JsonValue);
                break;
        }
    }

    private static void WriteScalar(IEmitter emitter, JsonValue? value)
    {
        switch (value?.GetValueKind())
        {
            case JsonValueKind.String:
                WriteString(emitter, value.GetValue<string>());
                break;
            case JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False:
                Plain(emitter, LuaText.ToText(value));
                break;
            default:
                Plain(emitter, NullText);
                break;
        }
    }

    private static void WriteString(IEmitter emitter, string text)
    {
        var style = text.Contains(NewLine, StringComparison.Ordinal) ? ScalarStyle.Literal
            : YamlScalars.Implicit(text).Value is JsonValue parsed && parsed.GetValueKind() == JsonValueKind.String && parsed.GetValue<string>() == text ? ScalarStyle.Plain
            : ScalarStyle.SingleQuoted;
        emitter.Emit(new Scalar(AnchorName.Empty, TagName.Empty, text, style, isPlainImplicit: true, isQuotedImplicit: true));
    }

    private static void Plain(IEmitter emitter, string text) =>
        emitter.Emit(new Scalar(AnchorName.Empty, TagName.Empty, text, ScalarStyle.Plain, isPlainImplicit: true, isQuotedImplicit: true));
}
