using System.Text;
using WoodRun.Configuration;
using WoodRun.Proxy.Timing;

namespace WoodRun.Host.Hosting;

internal static class RequestDebugTokenFile
{
    internal const string LogCategory = "WoodRun.RequestDebug";

    private const string FileName = ".request_debug_token";

    public static RequestDebugAccess? Initialize(WoodRunConfiguration configuration, ILogger logger)
    {
        if (!configuration.Runtime.RequestDebug || configuration.Cluster.Role == ClusterRole.ControlPlaneRole)
        {
            return null;
        }

        var token = configuration.Runtime.RequestDebugToken ?? Guid.NewGuid().ToString();
        var destination = Path.Combine(configuration.Prefix, FileName);
        try
        {
            Directory.CreateDirectory(configuration.Prefix);
            Write(destination, token);
            HostLog.TokenFileWritten(logger, destination);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            HostLog.TokenFileFailed(logger, destination, exception);
        }

        return new RequestDebugAccess(token);
    }

    private static void Write(string destination, string token)
    {
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        var stream = new FileStream(temporary, options);
        try
        {
            using (stream)
            {
                stream.Write(Encoding.UTF8.GetBytes(token));
            }

            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
