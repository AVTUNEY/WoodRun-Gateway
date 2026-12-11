namespace WoodRun.Data.Postgres.Migrations;

public static class MigrationCatalog
{
    private const string Teardown = "+teardown";

    public static IReadOnlyList<MigrationSubsystem> All { get; } =
    [
        Subsystem(MigrationSubsystem.Core,
            "000_base", "003_100_to_110", "004_110_to_120", "005_120_to_130+teardown", "006_130_to_140", "007_140_to_150",
            "008_150_to_200+teardown", "009_200_to_210+teardown", "010_210_to_211", "011_212_to_213", "012_213_to_220+teardown",
            "013_220_to_230", "014_230_to_270", "015_270_to_280", "016_280_to_300+teardown", "017_300_to_310", "018_310_to_320",
            "019_320_to_330", "020_330_to_340", "021_340_to_350", "022_350_to_360", "023_360_to_370", "024_380_to_390",
            "025_390_to_3100"),
        Subsystem("acl", "000_base_acl", "002_130_to_140", "003_200_to_210+teardown", "004_212_to_213+teardown"),
        Subsystem("acme", "000_base_acme", "001_280_to_300", "002_320_to_330", "003_350_to_360+teardown"),
        Subsystem("ai-proxy", "001_360_to_370+teardown"),
        Subsystem("basic-auth", "000_base_basic_auth", "002_130_to_140", "003_200_to_210+teardown"),
        Subsystem("bot-detection", "001_200_to_210+teardown"),
        Subsystem("hmac-auth", "000_base_hmac_auth", "002_130_to_140", "003_200_to_210+teardown"),
        Subsystem("http-log", "001_280_to_300+teardown"),
        Subsystem("ip-restriction", "001_200_to_210+teardown"),
        Subsystem("jwt", "000_base_jwt", "002_130_to_140", "003_200_to_210+teardown"),
        Subsystem("key-auth", "000_base_key_auth", "002_130_to_140", "003_200_to_210+teardown", "004_320_to_330"),
        Subsystem("oauth2", "000_base_oauth2", "003_130_to_140", "004_200_to_210+teardown", "005_210_to_211", "006_320_to_330", "007_320_to_330"),
        Subsystem("opentelemetry", "001_331_to_332+teardown"),
        Subsystem("post-function", "001_280_to_300+teardown"),
        Subsystem("pre-function", "001_280_to_300+teardown"),
        Subsystem("rate-limiting", "000_base_rate_limiting", "003_10_to_112", "004_200_to_210", "005_320_to_330", "006_350_to_360+teardown"),
        Subsystem("response-ratelimiting", "000_base_response_rate_limiting", "001_350_to_360+teardown"),
        Subsystem("session", "000_base_session", "001_add_ttl_index", "002_320_to_330", "003_330_to_3100"),
    ];

    public static IReadOnlyList<MigrationSubsystem> For(IReadOnlySet<string> loadedPlugins)
    {
        ArgumentNullException.ThrowIfNull(loadedPlugins);
        return [.. All.Where(subsystem => subsystem.Name == MigrationSubsystem.Core || loadedPlugins.Contains(subsystem.Name))];
    }

    private static MigrationSubsystem Subsystem(string name, params string[] migrations) =>
        new(name, [.. migrations.Select(static migration => migration.EndsWith(Teardown, StringComparison.Ordinal)
            ? new MigrationStep(migration[..^Teardown.Length], true)
            : new MigrationStep(migration, false))]);
}
