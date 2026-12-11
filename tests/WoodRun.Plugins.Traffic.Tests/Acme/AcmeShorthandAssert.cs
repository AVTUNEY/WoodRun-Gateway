using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal static class AcmeShorthandAssert
{
    public static void SameRedis(JsonNode expected, JsonNode received)
    {
        foreach (var field in new[] { "host", "port", "password", "database", "timeout", "ssl", "ssl_verify", "server_name" })
        {
            Assert.True(JsonNode.DeepEquals(expected[field], received[field]), field + ": " + received[field]?.ToJsonString());
        }

        Assert.True(JsonNode.DeepEquals(expected["extra_options"]!["scan_count"], received["extra_options"]!["scan_count"]));
        Assert.True(JsonNode.DeepEquals(expected["extra_options"]!["namespace"], received["extra_options"]!["namespace"]));
    }

    public static void SameLegacyRedis(JsonNode legacy, JsonNode received)
    {
        Assert.True(JsonNode.DeepEquals(legacy["host"], received["host"]));
        Assert.True(JsonNode.DeepEquals(legacy["port"], received["port"]));
        Assert.True(JsonNode.DeepEquals(legacy["auth"], received["password"]));
        Assert.True(JsonNode.DeepEquals(legacy["database"], received["database"]));
        Assert.True(JsonNode.DeepEquals(legacy["timeout"], received["timeout"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl"], received["ssl"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl_verify"], received["ssl_verify"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl_server_name"], received["server_name"]));
        Assert.True(JsonNode.DeepEquals(legacy["scan_count"], received["extra_options"]!["scan_count"]));
        Assert.True(JsonNode.DeepEquals(legacy["namespace"], received["extra_options"]!["namespace"]));
        Assert.True(JsonNode.DeepEquals(legacy["auth"], received["auth"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl_server_name"], received["ssl_server_name"]));
        Assert.True(JsonNode.DeepEquals(legacy["scan_count"], received["scan_count"]));
        Assert.True(JsonNode.DeepEquals(legacy["namespace"], received["namespace"]));
    }
}
