using Microsoft.Extensions.Primitives;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed class HeaderTransform(CompiledTransforms transforms)
{
    private const string Host = "host";

    public bool IsEmpty => transforms.RemoveHeaders.Count + transforms.RenameHeaders.Count + transforms.ReplaceHeaders.Count
        + transforms.AddHeaders.Count + transforms.AppendHeaders.Count == 0;

    public void Apply(PluginContext context, TemplateEnvironment environment)
    {
        var headers = new HeaderTable(context.Request.Headers);
        headers.Remove(Host);
        var cleared = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in transforms.RemoveHeaders)
        {
            if (headers.Remove(entry.Name.ToLowerInvariant()))
            {
                cleared.Add(entry.Name);
            }
        }

        foreach (var entry in transforms.RenameHeaders)
        {
            Rename(headers, cleared, entry.Name, entry.Render(environment) ?? "");
        }

        Replace(headers, environment);
        Add(headers, environment);
        Append(headers, environment);
        Write(context, headers, cleared);
    }

    private static void Rename(HeaderTable headers, HashSet<string> cleared, string oldName, string newName)
    {
        if (headers.Get(oldName) is not { } value)
        {
            return;
        }

        if (!string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
        {
            headers.Remove(oldName);
            headers.Set(newName.ToLowerInvariant(), value);
        }

        cleared.Add(oldName);
    }

    private void Replace(HeaderTable headers, TemplateEnvironment environment)
    {
        foreach (var entry in transforms.ReplaceHeaders)
        {
            var name = entry.Name.ToLowerInvariant();
            if (headers.Get(name) is not null || name == Host)
            {
                headers.Set(name, entry.Render(environment) ?? "");
            }
        }
    }

    private void Add(HeaderTable headers, TemplateEnvironment environment)
    {
        foreach (var entry in transforms.AddHeaders)
        {
            if (headers.Get(entry.Name) is null && !string.Equals(entry.Name, Host, StringComparison.OrdinalIgnoreCase))
            {
                headers.Set(entry.Name, entry.Render(environment) ?? "");
            }
        }
    }

    private void Append(HeaderTable headers, TemplateEnvironment environment)
    {
        foreach (var entry in transforms.AppendHeaders)
        {
            var value = entry.Render(environment) ?? "";
            headers.Set(entry.Name, headers.Get(entry.Name) is { } existing ? StringValues.Concat(existing, value) : new StringValues(value));
        }
    }

    private static void Write(PluginContext context, HeaderTable headers, HashSet<string> cleared)
    {
        foreach (var name in cleared)
        {
            context.ServiceRequest.ClearHeader(name);
        }

        foreach (var (name, values) in headers.Entries)
        {
            if (string.Equals(name, Host, StringComparison.OrdinalIgnoreCase))
            {
                context.ServiceRequest.SetHeader(name, values.ToString());
                continue;
            }

            context.Http.Request.Headers[name] = values;
        }
    }
}
