namespace WoodRun.Proxy.Responses;

internal static class ErrorTemplates
{
    private const string JsonTemplate = "{\n  \"message\":\"{0}\",\n  \"request_id\":\"{1}\"\n}";
    private const string HtmlTemplate = "<!doctype html>\n<html>\n  <head>\n    <meta charset=\"utf-8\">\n    <title>Error</title>\n  </head>\n  <body>\n    <h1>Error</h1>\n    <p>{0}.</p>\n    <p>request_id: {1}</p>\n  </body>\n</html>\n";
    private const string XmlTemplate = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<error>\n  <message>{0}</message>\n  <requestid>{1}</requestid>\n</error>\n";
    private const string PlainTemplate = "{0}\nrequest_id: {1}\n";

    public static string RenderFor(string contentType, string message, string requestId) =>
        Render(contentType switch
        {
            MimeTypes.JsonPlain => MimeTypes.Json,
            "text/html" => MimeTypes.Html,
            "application/xml" => MimeTypes.Xml,
            "text/plain" => MimeTypes.Plain,
            MimeTypes.Grpc => "",
            _ => contentType,
        }, message, requestId);

    public static string Render(string contentType, string message, string requestId)
    {
        var template = contentType switch
        {
            MimeTypes.Html => HtmlTemplate,
            MimeTypes.Xml => XmlTemplate,
            MimeTypes.Plain => PlainTemplate,
            "" => "",
            _ => JsonTemplate,
        };
        return template.Replace("{0}", message, StringComparison.Ordinal).Replace("{1}", requestId, StringComparison.Ordinal);
    }
}
