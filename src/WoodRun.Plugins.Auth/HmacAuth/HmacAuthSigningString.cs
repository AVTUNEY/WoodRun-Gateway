using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal static class HmacAuthSigningString
{
    private const string RequestTarget = "@request-target";
    private const string RequestLine = "request-line";
    private const string HttpVersionPrefix = " HTTP/";
    private const string Separator = ": ";

    public static void Write(PluginContext context, string headers, ref HmacAuthText text)
    {
        var first = true;
        foreach (var range in headers.AsSpan().Split(' '))
        {
            if (!first)
            {
                text.Append("\n");
            }

            first = false;
            var header = headers.AsSpan(range);
            var value = context.Request.GetHeader(LookupName(header));
            if (value is not null)
            {
                text.Append(header);
                text.Append(Separator);
                text.Append(value);
            }
            else
            {
                WriteMissing(context, header, ref text);
            }
        }
    }

    private static void WriteMissing(PluginContext context, ReadOnlySpan<char> header, ref HmacAuthText text)
    {
        if (header.SequenceEqual(RequestTarget))
        {
            text.Append(header);
            text.Append(Separator);
            text.AppendLowerAscii(context.Request.Method);
            text.Append(" ");
            text.Append(RequestUri(context));
            return;
        }

        if (header.SequenceEqual(RequestLine))
        {
            text.Append(context.Request.Method);
            text.Append(" ");
            text.Append(RequestUri(context));
            text.Append(HttpVersionPrefix);
            text.Append(HttpVersion(context.Http.Request.Protocol));
            return;
        }

        text.Append(header);
        text.Append(":");
    }

    private static string LookupName(ReadOnlySpan<char> header) =>
        header.Contains('_') ? string.Create(header.Length, header, static (target, source) => source.Replace(target, '_', '-')) : header.ToString();

    private static string RequestUri(PluginContext context) =>
        context.Http.Features.Get<IHttpRequestFeature>()?.RawTarget ?? context.Http.Request.Path.Value ?? "/";

    private static string HttpVersion(string protocol) =>
        HttpProtocol.IsHttp10(protocol) ? "1.0"
        : HttpProtocol.IsHttp2(protocol) ? "2.0"
        : HttpProtocol.IsHttp3(protocol) ? "3.0"
        : "1.1";
}
