namespace WoodRun.Plugins.Auth.HmacAuth;

internal readonly record struct HmacAuthAttempt(string? Failure, HmacAuthCredential? Credential)
{
    public static HmacAuthAttempt Fail(string message) => new(message, null);

    public static HmacAuthAttempt Success(HmacAuthCredential credential) => new(null, credential);
}
