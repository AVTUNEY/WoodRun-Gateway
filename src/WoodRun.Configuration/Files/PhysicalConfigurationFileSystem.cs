namespace WoodRun.Configuration.Files;

internal sealed class PhysicalConfigurationFileSystem(string workingDirectory) : IConfigurationFileSystem
{
    public bool Exists(string path)
    {
        var absolute = GetAbsolutePath(path);
        return File.Exists(absolute) || Directory.Exists(absolute);
    }

    public bool IsFile(string path) => File.Exists(GetAbsolutePath(path));

    public string? TryReadAllText(string path, out string? error)
    {
        try
        {
            error = null;
            return File.ReadAllText(GetAbsolutePath(path));
        }
        catch (IOException exception)
        {
            error = exception.Message;
            return null;
        }
        catch (UnauthorizedAccessException exception)
        {
            error = exception.Message;
            return null;
        }
    }

    public string GetAbsolutePath(string path) => PathNormalizer.Absolute(workingDirectory, path);
}
