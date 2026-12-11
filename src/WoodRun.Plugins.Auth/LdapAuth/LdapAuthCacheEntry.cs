namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed record LdapAuthCacheEntry(LdapBindOutcome Outcome, LdapCredential? Credential, long ExpiresAt);
