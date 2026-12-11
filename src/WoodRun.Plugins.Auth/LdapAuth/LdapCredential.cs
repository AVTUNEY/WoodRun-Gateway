using System.Text.Json;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed record LdapCredential(Credential Credential, string Username)
{
    public static LdapCredential Create(string key, string username, string password)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("id", key);
            writer.WriteString("username", username);
            writer.WriteString("password", password);
            writer.WriteEndObject();
        }

        using var document = JsonDocument.Parse(buffer.ToArray());
        return new LdapCredential(new Credential(key, null, document.RootElement.Clone()), username);
    }
}
