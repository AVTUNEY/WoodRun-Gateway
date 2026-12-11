using WoodRun.Configuration.Files;

namespace WoodRun.Configuration.Tests.Support;

internal sealed class FakeFileSystem : IConfigurationFileSystem
{
    public const string WorkingDirectory = "/woodrun";

    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    public FakeFileSystem AddFile(string path, string content = "")
    {
        _files[GetAbsolutePath(path)] = content;
        return this;
    }

    public bool Exists(string path)
    {
        var absolute = GetAbsolutePath(path);
        return _files.ContainsKey(absolute) || _files.Keys.Any(file => file.StartsWith(absolute + "/", StringComparison.Ordinal));
    }

    public bool IsFile(string path) => _files.ContainsKey(GetAbsolutePath(path));

    public string? TryReadAllText(string path, out string? error)
    {
        if (_files.TryGetValue(GetAbsolutePath(path), out var content))
        {
            error = null;
            return content;
        }

        error = "No such file or directory";
        return null;
    }

    public string GetAbsolutePath(string path) => PathNormalizer.Absolute(WorkingDirectory, path);
}
