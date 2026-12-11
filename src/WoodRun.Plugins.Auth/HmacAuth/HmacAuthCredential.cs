using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal sealed record HmacAuthCredential(Credential Credential, string Username, byte[] Secret);
