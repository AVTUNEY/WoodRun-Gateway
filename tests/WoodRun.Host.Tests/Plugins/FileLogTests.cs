using System.Text.Json.Nodes;

namespace WoodRun.Host.Tests.Plugins;

public sealed class FileLogTests
{
    [Fact(DisplayName = "logs to file")]
    public async Task Writes_one_json_line_per_request()
    {
        var path = Path.Combine(Path.GetTempPath(), "woodrun-file-log-" + Guid.NewGuid().ToString("N") + ".log");
        await using var gateway = await TestGateway.StartAsync("""
            {"_format_version":"3.0","routes":[{"name":"logged","paths":["/logged"],"plugins":[
                {"name":"request-termination","config":{"status_code":200,"message":"ok"}},
                {"name":"file-log","config":{"path":"PATH"}}]}]}
            """.Replace("PATH", path, StringComparison.Ordinal));

        using var first = await gateway.Proxy.GetAsync("/logged?a=1", TestContext.Current.CancellationToken);
        using var second = await gateway.Proxy.GetAsync("/logged", TestContext.Current.CancellationToken);
        var lines = await ReadLinesAsync(path, 2);

        Assert.Equal(2, lines.Count);
        var log = JsonNode.Parse(lines[0])!;
        Assert.Equal("logged", log["route"]!["name"]!.GetValue<string>());
        Assert.Equal("1", log["request"]!["querystring"]!["a"]!.GetValue<string>());
        Assert.Equal(200, log["response"]!["status"]!.GetValue<int>());
        Assert.Equal("gateway", log["source"]!.GetValue<string>());
        File.Delete(path);
    }

    private static async Task<IReadOnlyList<string>> ReadLinesAsync(string path, int expected)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            if (File.Exists(path) && File.ReadAllLines(path) is { } lines && lines.Length >= expected)
            {
                return lines;
            }

            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        return File.Exists(path) ? File.ReadAllLines(path) : [];
    }
}
