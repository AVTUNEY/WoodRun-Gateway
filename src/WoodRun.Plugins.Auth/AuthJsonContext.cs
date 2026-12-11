using System.Text.Json.Serialization;
using WoodRun.Plugins.Auth.KeyAuth;

namespace WoodRun.Plugins.Auth;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(KeyAuthConfig))]
[JsonSerializable(typeof(BasicAuth.BasicAuthConfig))]
[JsonSerializable(typeof(Acl.AclConfig))]
[JsonSerializable(typeof(Jwt.JwtConfig))]
[JsonSerializable(typeof(HmacAuth.HmacAuthConfig))]
[JsonSerializable(typeof(LdapAuth.LdapAuthConfig))]
[JsonSerializable(typeof(Session.SessionConfig))]
[JsonSerializable(typeof(OAuth2.OAuth2Config))]
internal sealed partial class AuthJsonContext : JsonSerializerContext;
