namespace WoodRun.Plugins.Observability.Zipkin;

internal static class ZipkinServiceTags
{
    public static void Apply(ZipkinSpan span, in ZipkinLogInput input)
    {
        if (input.Service is { } service)
        {
            span.SetTag(ZipkinTags.Service, service.Id);
            if (service.Name is { } serviceName)
            {
                span.ServiceName = serviceName;
                span.SetTag(ZipkinTags.ServiceName, serviceName);
            }
        }

        if (input.Route is { } route)
        {
            span.SetTag(ZipkinTags.Route, route.Id);
            if (route.Name is { } routeName)
            {
                span.SetTag(ZipkinTags.RouteName, routeName);
            }
        }
    }
}
