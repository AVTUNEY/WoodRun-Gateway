using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2AccessToken(OAuth2Config config)
{
    private const string AccessTokenParameter = "access_token";
    private const string ContentType = "content-type";
    private const string FormUrlEncoded = "application/x-www-form-urlencoded";
    private const string Get = "GET";

    private readonly string _headerName = config.AuthHeaderName!;

    public async ValueTask<string?> ParseAsync(PluginContext context)
    {
        var header = context.Request.GetHeader(_headerName);
        string? token;
        var fromHeader = false;
        if (header is not null)
        {
            (token, fromHeader) = FromHeader(header);
        }
        else
        {
            token = (await OAuth2Parameters.ReadAsync(context)).Text(AccessTokenParameter);
            if (token is null)
            {
                return null;
            }
        }

        if (config.HideCredentials)
        {
            await HideAsync(context, fromHeader);
        }

        return token;
    }

    private static (string Token, bool FromHeader) FromHeader(string header)
    {
        var rest = header.AsSpan();
        var scheme = NextWord(ref rest);
        var token = NextWord(ref rest);
        var isTwoWords = !token.IsEmpty && NextWord(ref rest).IsEmpty;
        if (isTwoWords && (scheme.Equals("token", StringComparison.OrdinalIgnoreCase) || scheme.Equals("bearer", StringComparison.OrdinalIgnoreCase)))
        {
            return (token.ToString(), true);
        }

        return (header, false);
    }

    private static ReadOnlySpan<char> NextWord(ref ReadOnlySpan<char> text)
    {
        var start = 0;
        while (start < text.Length && OAuth2LuaText.IsSpace(text[start]))
        {
            start++;
        }

        var end = start;
        while (end < text.Length && !OAuth2LuaText.IsSpace(text[end]))
        {
            end++;
        }

        var word = text[start..end];
        text = text[end..];
        return word;
    }

    private async ValueTask HideAsync(PluginContext context, bool fromHeader)
    {
        if (fromHeader)
        {
            context.ServiceRequest.ClearHeader(_headerName);
            return;
        }

        context.ServiceRequest.ClearQueryArgument(AccessTokenParameter);
        var contentType = context.Request.GetHeader(ContentType);
        if (context.Request.Method != Get && contentType is not null && contentType.Contains(FormUrlEncoded, StringComparison.Ordinal))
        {
            var body = (await context.Request.GetBodyAsync()).AsObject ?? [];
            body.Remove(AccessTokenParameter);
            context.ServiceRequest.SetBody(body);
        }
    }
}
