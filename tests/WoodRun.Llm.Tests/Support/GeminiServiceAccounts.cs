using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace WoodRun.Llm.Tests.Support;

internal static class GeminiServiceAccounts
{
    public static RSA Key { get; } = RSA.Create(2048);

    public static string Json(string tokenUri) => new JsonObject
    {
        ["type"] = "service_account",
        ["client_email"] = "woodrun@project.iam.gserviceaccount.com",
        ["private_key"] = Key.ExportPkcs8PrivateKeyPem(),
        ["token_uri"] = tokenUri,
    }.ToJsonString();
}
