using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal static class JsonFields
{
    public static bool Apply(JsonObject parameters, bool hasBody, CompiledTransforms transforms, TemplateEnvironment environment)
    {
        var changed = false;
        foreach (var entry in hasBody ? transforms.RemoveBody : [])
        {
            parameters.Remove(entry.Name);
            changed = true;
        }

        foreach (var entry in hasBody ? transforms.RenameBody : [])
        {
            changed = Rename(parameters, entry.Name, entry.Render(environment) ?? "") || changed;
        }

        foreach (var entry in hasBody ? transforms.ReplaceBody : [])
        {
            if (IsTruthy(parameters, entry.Name))
            {
                parameters[entry.Name] = entry.Render(environment);
                changed = true;
            }
        }

        foreach (var entry in transforms.AddBody)
        {
            if (!IsTruthy(parameters, entry.Name))
            {
                parameters[entry.Name] = entry.Render(environment);
                changed = true;
            }
        }

        foreach (var entry in transforms.AppendBody)
        {
            parameters[entry.Name] = Append(parameters[entry.Name], entry.Render(environment) ?? "");
            changed = true;
        }

        return changed;
    }

    private static bool IsTruthy(JsonObject parameters, string name) =>
        parameters.TryGetPropertyValue(name, out var value) && value?.GetValueKind() != JsonValueKind.False;

    private static bool Rename(JsonObject parameters, string oldName, string newName)
    {
        if (oldName == newName || !IsTruthy(parameters, oldName))
        {
            return false;
        }

        var value = parameters[oldName];
        parameters.Remove(oldName);
        parameters[newName] = value?.DeepClone();
        return true;
    }

    private static JsonNode Append(JsonNode? current, string value)
    {
        switch (current)
        {
            case JsonValue text when text.GetValueKind() == JsonValueKind.String:
                return new JsonArray(JsonValue.Create(text.GetValue<string>()), JsonValue.Create(value));
            case JsonArray array:
                var copy = array.DeepClone().AsArray();
                copy.Add((JsonNode)JsonValue.Create(value));
                return copy;
            case JsonObject table:
                var updated = table.DeepClone().AsObject();
                updated["1"] = value;
                return updated;
            default:
                return new JsonArray(JsonValue.Create(value));
        }
    }
}
