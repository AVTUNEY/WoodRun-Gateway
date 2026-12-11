namespace WoodRun.Data.Postgres.Migrations;

internal static class SchemaFiles
{
    private const string ResourcePrefix = "WoodRun.Data.Postgres.Schema.";

    public static string? Ddl(string subsystem)
    {
        using var stream = typeof(SchemaFiles).Assembly.GetManifestResourceStream(string.Concat(ResourcePrefix, subsystem, ".sql"));
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
