using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal sealed class HmacAuthAuthenticator(HmacAuthConfig config, HmacAuthCredentials credentials, TimeProvider time)
{
    public const string SignatureNotSame = "HMAC signature does not match";

    private const string Unauthorized = "Unauthorized";
    private const string SignatureNotValid = "HMAC signature cannot be verified";
    private const string DateRequired = "HMAC signature cannot be verified, a valid date or x-date header is required for HMAC Authentication";
    private const string Authorization = "authorization";
    private const string ProxyAuthorization = "proxy-authorization";
    private const string Date = "date";
    private const string XDate = "x-date";

    private readonly string[] _enforceHeaders = [.. config.EnforceHeaders];
    private readonly string[] _algorithms = [.. config.Algorithms];

    public HmacAuthAttempt Authenticate(PluginContext context)
    {
        var request = context.Request;
        var authorization = request.GetHeader(Authorization);
        var proxyAuthorization = request.GetHeader(ProxyAuthorization);
        if (authorization is null && proxyAuthorization is null)
        {
            return HmacAuthAttempt.Fail(Unauthorized);
        }

        if (!IsWithinClockSkew(request, XDate) && !IsWithinClockSkew(request, Date))
        {
            return HmacAuthAttempt.Fail(DateRequired);
        }

        if (Retrieve(context, authorization, proxyAuthorization) is not { } parameters || !AreAcceptable(parameters))
        {
            return HmacAuthAttempt.Fail(SignatureNotValid);
        }

        if (credentials.Find(parameters.Username) is not { } credential)
        {
            return HmacAuthAttempt.Fail(SignatureNotValid);
        }

        return HmacAuthSignature.Matches(context, parameters, credential.Secret)
            ? HmacAuthAttempt.Success(credential)
            : HmacAuthAttempt.Fail(SignatureNotSame);
    }

    private bool IsWithinClockSkew(ClientRequest request, string header) =>
        request.GetHeader(header) is { } date
        && HmacAuthHttpDate.TryParse(date, out var requestTime)
        && Math.Abs(time.GetUtcNow().ToUnixTimeSeconds() - requestTime) <= config.ClockSkew;

    private HmacAuthParameters? Retrieve(PluginContext context, string? authorization, string? proxyAuthorization)
    {
        if (HmacAuthParameters.Parse(proxyAuthorization) is { } proxyParameters)
        {
            if (config.HideCredentials)
            {
                context.ServiceRequest.ClearHeader(ProxyAuthorization);
            }

            return proxyParameters;
        }

        if (config.HideCredentials)
        {
            context.ServiceRequest.ClearHeader(Authorization);
        }

        return HmacAuthParameters.Parse(authorization);
    }

    private bool AreAcceptable(HmacAuthParameters parameters)
    {
        foreach (var header in _enforceHeaders)
        {
            if (!IsSigned(parameters.Headers, header))
            {
                return false;
            }
        }

        return Array.IndexOf(_algorithms, parameters.Algorithm) >= 0;
    }

    private static bool IsSigned(string headers, string header)
    {
        foreach (var range in headers.AsSpan().Split(' '))
        {
            if (headers.AsSpan(range).SequenceEqual(header))
            {
                return true;
            }
        }

        return false;
    }
}
