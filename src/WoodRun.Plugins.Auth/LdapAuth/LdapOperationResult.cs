namespace WoodRun.Plugins.Auth.LdapAuth;

internal readonly record struct LdapOperationResult(bool Succeeded, string? Error)
{
    public static LdapOperationResult Success { get; } = new(true, null);

    public static LdapOperationResult Failure(string error) => new(false, error);
}
