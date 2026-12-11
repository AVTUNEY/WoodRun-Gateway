using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Host.Tests.RequestDebug;

public sealed class RequestDebugTokenLogTests
{
    [Fact]
    public void Startup_logs_the_path_and_keeps_the_bearer_in_the_file()
    {
        var directory = Directory.CreateTempSubdirectory("woodrun-token-log-");
        var path = Path.Combine(directory.FullName, ".request_debug_token");
        var token = Guid.NewGuid().ToString();
        var logger = new TokenFileLogCapture();
        try
        {
            var settings = new Dictionary<string, ConfigurationValue> { ["prefix"] = directory.FullName, ["request_debug_token"] = token };
            var configuration = new WoodRunConfigurationLoader().Load(overrides: settings).Configuration!;
            Assert.NotNull(RequestDebugTokenFile.Initialize(configuration, logger));
            Assert.Equal(token, File.ReadAllText(path));
            Assert.Equal($"Request debug token file written to {path}", Assert.Single(logger.Messages));
            Assert.Contains(logger.Properties, pair => pair.Key == "Path" && Equals(pair.Value, path));
            Assert.DoesNotContain(logger.Properties, pair => pair.Value?.ToString()?.Contains(token, StringComparison.Ordinal) == true);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
