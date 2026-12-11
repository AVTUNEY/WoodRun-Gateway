using Microsoft.AspNetCore.Http;

namespace WoodRun.Admin.Http;

internal sealed class MethodTable
{
    private const string AllowHeader = "Allow";
    private const string AllowMethodsHeader = "Access-Control-Allow-Methods";
    private const string DefaultAllowedHeaders = "Content-Type";

    private readonly Dictionary<string, Func<HttpContext, Task>> _handlers = new(StringComparer.OrdinalIgnoreCase);

    public MethodTable On(string method, Func<HttpContext, Task> handler)
    {
        _handlers[method] = handler;
        return this;
    }

    public Task DispatchAsync(HttpContext context)
    {
        var method = context.Request.Method;
        if (_handlers.TryGetValue(method, out var handler))
        {
            return handler(context);
        }

        if (HttpMethods.IsHead(method) && _handlers.TryGetValue(HttpMethods.Get, out var get))
        {
            return get(context);
        }

        return HttpMethods.IsOptions(method) ? OptionsAsync(context) : AdminResponse.MethodNotAllowedAsync(context);
    }

    private Task OptionsAsync(HttpContext context)
    {
        var allowed = string.Join(", ", AllowedMethods());
        var headers = context.Response.Headers;
        headers[AllowHeader] = allowed;
        headers[AllowMethodsHeader] = allowed;
        if (headers[ResponseHeaders.AllowHeaders].Count == 0)
        {
            headers[ResponseHeaders.AllowHeaders] = DefaultAllowedHeaders;
        }

        return AdminResponse.EmptyAsync(context, StatusCodes.Status204NoContent);
    }

    private SortedSet<string> AllowedMethods()
    {
        var methods = new SortedSet<string>(_handlers.Keys.Select(static key => key.ToUpperInvariant()), StringComparer.Ordinal)
        {
            HttpMethods.Options,
        };
        if (methods.Contains(HttpMethods.Get))
        {
            methods.Add(HttpMethods.Head);
        }

        return methods;
    }
}
