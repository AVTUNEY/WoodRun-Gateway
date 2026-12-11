namespace WoodRun.Configuration.Files;

internal interface IConfigurationFileSystem
{
    bool Exists(string path);

    bool IsFile(string path);

    string? TryReadAllText(string path, out string? error);

    string GetAbsolutePath(string path);
}
