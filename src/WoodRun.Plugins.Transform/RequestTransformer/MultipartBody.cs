using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal static class MultipartBody
{
    public static string? Transform(string body, string? contentType, CompiledTransforms transforms, TemplateEnvironment environment)
    {
        var form = MultipartForm.Parse(body, contentType);
        var hasBody = body.Length > 0;
        var changed = hasBody && Rename(form, transforms.RenameBody, environment);
        foreach (var entry in hasBody ? transforms.RemoveBody : [])
        {
            form.Delete(entry.Name);
            changed = true;
        }

        foreach (var entry in hasBody ? transforms.ReplaceBody : [])
        {
            if (form.Has(entry.Name))
            {
                form.Delete(entry.Name);
                form.SetSimple(entry.Name, entry.Render(environment) ?? "");
                changed = true;
            }
        }

        foreach (var entry in transforms.AddBody)
        {
            if (!form.Has(entry.Name))
            {
                form.SetSimple(entry.Name, entry.Render(environment) ?? "");
                changed = true;
            }
        }

        return changed ? form.ToString() : null;
    }

    private static bool Rename(MultipartForm form, IReadOnlyList<TransformEntry> entries, TemplateEnvironment environment)
    {
        var changed = false;
        foreach (var entry in entries)
        {
            var newName = entry.Render(environment) ?? "";
            if (form.Get(entry.Name) is { } value && entry.Name != newName)
            {
                form.SetSimple(newName, value);
                form.Delete(entry.Name);
                changed = true;
            }
        }

        return changed;
    }
}
