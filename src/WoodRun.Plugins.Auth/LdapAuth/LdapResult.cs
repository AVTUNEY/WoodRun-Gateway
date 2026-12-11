namespace WoodRun.Plugins.Auth.LdapAuth;

internal readonly record struct LdapResult(long MessageId, int ProtocolOperation, long ResultCode, string MatchedDn, string DiagnosticMessage);
