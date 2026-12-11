namespace WoodRun.Host.Hosting;

internal static class NodeIdFile
{
    public const string FileName = "woodrun.id";

    public static string Resolve(string? configured, string prefix)
    {
        if (configured is { Length: > 0 })
        {
            return configured;
        }

        var path = Path.Combine(prefix, FileName);
        if (File.Exists(path) && File.ReadAllText(path).Trim() is var stored && Guid.TryParse(stored, out _))
        {
            return stored;
        }

        var id = Guid.NewGuid().ToString();
        try
        {
            Directory.CreateDirectory(prefix);
            File.WriteAllText(path, id);
        }
        catch (IOException)
        {
            return id;
        }
        catch (UnauthorizedAccessException)
        {
            return id;
        }

        return id;
    }
}
