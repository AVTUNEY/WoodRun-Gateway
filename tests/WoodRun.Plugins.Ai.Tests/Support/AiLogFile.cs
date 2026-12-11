using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal sealed class AiLogFile : IDisposable
{
    private const int Attempts = 100;
    private static readonly TimeSpan _pause = TimeSpan.FromMilliseconds(50);

    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "woodrun-ai-log-" + Guid.NewGuid().ToString("N") + ".log");

    public int Mark() => Lines().Length;

    public async Task<JsonObject> NextEntryAsync(int mark)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var lines = Lines();
            if (lines.Length > mark)
            {
                return JsonNode.Parse(lines[mark])!.AsObject();
            }

            await Task.Delay(_pause, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("log file does not contain JSON");
    }

    public void Dispose() => File.Delete(Path);

    private string[] Lines() => File.Exists(Path) ? [.. File.ReadAllLines(Path).Where(static line => line.Length > 0)] : [];
}
