using System.Globalization;
using WoodRun.Cli;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Tests.Migrations;

internal sealed class MigrationsCli(PostgresOptions database)
{
    public async Task<(int Code, string Stdout, string Stderr)> RunAsync(string arguments, string plugins = "bundled")
    {
        var configuration = Path.Combine(Path.GetTempPath(), "woodrun-migrations-" + Guid.NewGuid().ToString("N") + ".conf");
        await File.WriteAllTextAsync(configuration, string.Create(CultureInfo.InvariantCulture, $"""
            database = postgres
            pg_host = {database.Host}
            pg_port = {database.Port}
            pg_user = {database.User}
            pg_password = {database.Password}
            pg_database = {database.Database}
            plugins = {plugins}
            """));
        try
        {
            using var stdout = new StringWriter();
            using var stderr = new StringWriter();
            var code = await new CliApplication().RunAsync(["migrations", .. arguments.Split(' '), "-c", configuration], new CliOutput(stdout, stderr), TestContext.Current.CancellationToken);
            return (code, stdout.ToString(), stderr.ToString());
        }
        finally
        {
            File.Delete(configuration);
        }
    }
}
