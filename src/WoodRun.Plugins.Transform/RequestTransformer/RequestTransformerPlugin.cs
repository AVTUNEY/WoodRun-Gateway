using System.Text;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Requests;
using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed class RequestTransformerPlugin(RequestTransformerConfig config) : IPluginHandler, IAccessPhase
{
    private readonly CompiledTransforms _transforms = new(config);
    private readonly HeaderTransform _headers = new(new CompiledTransforms(config));

    public async ValueTask AccessAsync(PluginContext context)
    {
        var environment = new TemplateEnvironment(context);
        TransformUri(context, environment);
        await TransformMethodAsync(context);
        _headers.Apply(context, environment);
        await BodyTransform.ApplyAsync(context, _transforms, environment);
        QueryTransform.Apply(context, _transforms, environment);
    }

    private void TransformUri(PluginContext context, TemplateEnvironment environment)
    {
        if (_transforms.Uri is { } uri)
        {
            context.ServiceRequest.SetPath(uri.Render(environment));
        }
    }

    private async ValueTask TransformMethodAsync(PluginContext context)
    {
        if (config.HttpMethod is not { } method)
        {
            return;
        }

        context.ServiceRequest.SetMethod(method.ToUpperInvariant());
        if (method is not ("GET" or "HEAD" or "TRACE") || BodyTransform.KindOf(context.Request.GetHeader("Content-Type")) != RequestBodyReader.FormUrlEncoded)
        {
            return;
        }

        var parameters = QueryArgs.Parse(Encoding.UTF8.GetString(await context.Request.GetRawBodyAsync(context.Http.RequestAborted)));
        if (parameters.Arguments.Count == 0)
        {
            return;
        }

        var query = ArgTable.From(context.Request.GetQuery());
        foreach (var argument in parameters.Arguments)
        {
            var value = argument.Value is null ? ArgValue.Flag : ArgValue.Text(argument.Value);
            query.Set(argument.Name, query.Get(argument.Name) is { } existing ? existing.Append(value) : value);
        }

        context.ServiceRequest.SetRawQuery(query.Encode(sorted: true));
    }
}
