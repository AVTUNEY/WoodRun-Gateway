using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Pdk.Aws;

public static class AwsSignatureV4
{
    public const string Algorithm = "AWS4-HMAC-SHA256";
    public const string DateHeader = "X-Amz-Date";
    public const string SecurityTokenHeader = "X-Amz-Security-Token";
    public const string AuthorizationHeader = "Authorization";

    private const string TimestampFormat = "yyyyMMdd'T'HHmmss'Z'";
    private const string DateFormat = "yyyyMMdd";
    private const string ScopeTerminator = "aws4_request";
    private const string SecretPrefix = "AWS4";

    public static AwsSignature Sign(AwsSigningRequest request, AwsCredentials credentials, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(credentials);
        var timestamp = Timestamp(now);
        var date = now.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture);
        var (headers, addAuthorization) = SigningHeaders(request, credentials, timestamp);
        var (canonicalHeaders, signedHeaders) = Canonicalize(headers);
        var canonicalRequest = string.Join('\n',
            request.Method,
            AwsUriEncoding.CanonicalPath(request.Path),
            AwsUriEncoding.CanonicalQuery(request.Query),
            canonicalHeaders,
            signedHeaders,
            Hex(SHA256.HashData(request.Body ?? [])));
        var scope = date + "/" + request.Region + "/" + request.Service + "/" + ScopeTerminator;
        var stringToSign = string.Join('\n', Algorithm, timestamp, scope, Hex(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest))));
        var secret = credentials.SecretAccessKey ?? throw new InvalidOperationException("attempt to concatenate a nil secret access key");
        var signature = Hex(HMACSHA256.HashData(SigningKey(secret, date, request.Region, request.Service), Encoding.UTF8.GetBytes(stringToSign)));
        var authorization = Algorithm + " Credential=" + credentials.AccessKeyId + "/" + scope + ", SignedHeaders=" + signedHeaders + ", Signature=" + signature;
        if (addAuthorization)
        {
            headers[AuthorizationHeader] = authorization;
        }

        return new AwsSignature([.. headers], canonicalRequest, stringToSign, authorization);
    }

    public static string Timestamp(DateTimeOffset now) => now.ToUniversalTime().ToString(TimestampFormat, CultureInfo.InvariantCulture);

    public static byte[] SigningKey(string secret, string date, string region, string service)
    {
        var key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(SecretPrefix + secret), Encoding.UTF8.GetBytes(date));
        key = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(region));
        key = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(service));
        return HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(ScopeTerminator));
    }

    public static string TitleCase(string name)
    {
        var characters = name.ToCharArray();
        for (var index = 0; index < characters.Length; index++)
        {
            if ((index == 0 || characters[index - 1] == '-') && char.IsAsciiLetterOrDigit(characters[index]))
            {
                characters[index] = char.ToUpperInvariant(characters[index]);
            }
        }

        return new string(characters);
    }

    private static (OrderedDictionary<string, string> Headers, bool AddAuthorization) SigningHeaders(AwsSigningRequest request, AwsCredentials credentials, string timestamp)
    {
        var headers = new OrderedDictionary<string, string>(StringComparer.Ordinal) { [DateHeader] = timestamp };
        if (credentials.SessionToken is { } token)
        {
            headers[SecurityTokenHeader] = token;
        }

        var addAuthorization = true;
        foreach (var (name, value) in request.Headers)
        {
            var titled = TitleCase(name);
            addAuthorization &= titled != AuthorizationHeader;
            headers[titled] = value;
        }

        return (headers, addAuthorization);
    }

    private static (string Canonical, string Signed) Canonicalize(OrderedDictionary<string, string> headers)
    {
        var values = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, value) in headers)
        {
            if (!values.TryAdd(name.ToLowerInvariant(), value.Trim()))
            {
                throw new InvalidOperationException("header collision");
            }
        }

        var canonical = new StringBuilder();
        foreach (var (name, value) in values)
        {
            canonical.Append(name).Append(':').Append(value).Append('\n');
        }

        return (canonical.ToString(), string.Join(';', values.Keys));
    }

    private static string Hex(byte[] bytes) => Convert.ToHexStringLower(bytes);
}
