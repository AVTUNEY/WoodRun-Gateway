using System.Text.Json.Nodes;

namespace WoodRun.Llm.Tests.Support;

internal static class Fixtures
{
    public static string Path(string relative) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", relative);

    public static string Text(string relative) => File.ReadAllText(Path(relative));

    public static byte[] Bytes(string relative) => File.ReadAllBytes(Path(relative));

    public static JsonObject Json(string relative) => JsonNode.Parse(Text(relative))!.AsObject();
}
