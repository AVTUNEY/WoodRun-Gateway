using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Behavior;

public sealed class VaultReferencesTests
{
    private const string UnresolvableReference = "{vault://test-env/test}";

    [Fact]
    public void Load_CollectsReferences()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_database"] = "{vault://env/pg-database}" });

        Assert.Contains(new VaultReference("pg_database", null, "{vault://env/pg-database}"), configuration.VaultReferences);
        Assert.Equal("{vault://env/pg-database}", configuration.Database.Postgres.Database);
    }

    [Fact]
    public void Load_ResolvesCollectedReferences()
    {
        var environment = new FakeEnvironment().Set("PG_DATABASE", "pg-database");

        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_database"] = "{vault://env/pg-database}" }, environment: environment);

        Assert.Equal("pg-database", configuration.Database.Postgres.Database);
    }

    [Fact]
    public void Load_CollectsReferencesInTypedProperties()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_port"] = "{vault://env/pg-port#0}" });

        Assert.Contains(new VaultReference("pg_port", null, "{vault://env/pg-port#0}"), configuration.VaultReferences);
    }

    [Fact]
    public void Load_InfersTheTypeOfResolvedReferences()
    {
        var environment = new FakeEnvironment().Set("PG_PORT", "5000");

        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_port"] = "{vault://env/pg-port#0}" }, environment: environment);

        Assert.Equal(5000, configuration.Database.Postgres.Port);
    }

    [Fact]
    public void Load_ResolvesEnvironmentReferencesInBasicProperties()
    {
        var environment = new FakeEnvironment().Set("VAULT_PG", "postgres");

        var configuration = TestConfiguration.LoadValid(overrides: new() { ["database"] = "{vault://env/vault_pg}" }, environment: environment);

        Assert.Equal("postgres", configuration.Database.Database);
    }

    [Fact]
    public void Load_CollectsReferencesInsideLists()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["db_cache_warmup_entities"] = "services, {vault://env/entities}" });

        Assert.Contains(new VaultReference("db_cache_warmup_entities", 2, "{vault://env/entities}"), configuration.VaultReferences);
    }

    [Theory]
    [InlineData("database")]
    [InlineData("lua_ssl_trusted_certificate")]
    public void Load_FailsForUnresolvedReferencesInValidatedProperties(string property)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = UnresolvableReference });

        Assert.NotNull(result.Error);
    }

    [Fact]
    public void Load_LeavesUnresolvedNumbersUnset()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["lua_ssl_verify_depth"] = UnresolvableReference });

        Assert.Null(configuration.Number("lua_ssl_verify_depth"));
    }

    [Fact]
    public void Load_KeepsUnresolvedReferencesInVaults()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["vaults"] = UnresolvableReference });

        Assert.Equal(UnresolvableReference, configuration.Vaults[0]);
    }

    [Fact]
    public void Load_TurnsAnUnresolvedPrefixIntoAnAbsolutePath()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["prefix"] = UnresolvableReference });

        Assert.EndsWith("{vault:/test-env/test}", configuration.Prefix, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("lmdb_environment_path")]
    [InlineData("lmdb_map_size")]
    [InlineData("lua_ssl_protocols")]
    [InlineData("nginx_http_lua_ssl_protocols")]
    [InlineData("nginx_stream_lua_ssl_protocols")]
    [InlineData("vault_env_prefix")]
    public void Load_KeepsUnresolvedReferencesInBasicProperties(string property)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = UnresolvableReference });

        Assert.Null(result.Error);
        Assert.EndsWith(UnresolvableReference, result.Configuration!.Text(property), StringComparison.Ordinal);
    }

    [Fact]
    public void Start_fails_on_an_unresolved_reference()
    {
        var loader = new WoodRunConfigurationLoader(new FakeEnvironment(), TestConfiguration.CreateFileSystem());

        var result = loader.Load(overrides: new Dictionary<string, ConfigurationValue> { ["pg_password"] = UnresolvableReference }, references: ReferenceMode.FailUnresolved);

        Assert.Equal("failed to dereference '{vault://test-env/test}': could not find vault (test-env) for config option 'pg_password'", Assert.Single(result.Errors));
    }

    [Fact]
    public void Commands_mark_unresolved_references()
    {
        var loader = new WoodRunConfigurationLoader(new FakeEnvironment().Set("PG_USER", "admin"), TestConfiguration.CreateFileSystem());

        var result = loader.Load(overrides: new Dictionary<string, ConfigurationValue> { ["pg_password"] = UnresolvableReference, ["pg_user"] = "{vault://env/pg-user}" }, references: ReferenceMode.MarkUnresolved);

        Assert.Equal("_INVALID_VAULT_WOODRUN_REFERENCE", result.Configuration!.Database.Postgres.Password);
        Assert.Equal("admin", result.Configuration.Database.Postgres.User);
    }
}
