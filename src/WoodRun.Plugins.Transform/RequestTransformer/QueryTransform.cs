using WoodRun.Pdk.Context;
using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal static class QueryTransform
{
    public static void Apply(PluginContext context, CompiledTransforms transforms, TemplateEnvironment environment)
    {
        if (!transforms.HasQuery)
        {
            return;
        }

        var query = ArgTable.From(context.Request.GetQuery());
        foreach (var entry in transforms.RemoveQuery)
        {
            query.Remove(entry.Name);
        }

        foreach (var entry in transforms.RenameQuery)
        {
            query.Rename(entry.Name, entry.Render(environment) ?? "");
        }

        query.SetText(transforms.ReplaceQuery, environment, replace: true);
        query.SetText(transforms.AddQuery, environment, replace: false);

        foreach (var entry in transforms.AppendQuery)
        {
            query.Append(entry.Name, entry.Render(environment) ?? "");
        }

        context.ServiceRequest.SetRawQuery(query.Encode(sorted: true));
    }
}
