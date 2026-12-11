using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Plugins.Auth.OAuth2;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Plugins;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2SchemaPostgresTests(PostgresServer server)
{
    private static readonly string[] _oauth2Entities = ["oauth2_credentials", "oauth2_authorization_codes", "oauth2_tokens"];

    [Fact(DisplayName = "Plugin: oauth2 [#postgres] (schema) when deleting a service deletes associated oauth2 entities")]
    public async Task Deleting_a_service_deletes_tokens_and_codes()
    {
        var daos = await RegistryAsync();
        var service = await InsertAsync(daos, "services", new() { ["host"] = "example.test" });
        var consumer = await InsertAsync(daos, "consumers", new() { ["username"] = "bob" });
        var credential = await InsertAsync(daos, "oauth2_credentials", new() { ["name"] = "oauth2 credential", ["client_secret"] = "secret", ["redirect_uris"] = new JsonArray("http://example.com"), ["consumer"] = Key(consumer) });
        var token = await InsertAsync(daos, "oauth2_tokens", new() { ["credential"] = Key(credential), ["service"] = Key(service), ["token_type"] = "bearer", ["expires_in"] = 1000000000, ["scope"] = "default" });
        var code = await InsertAsync(daos, "oauth2_authorization_codes", new() { ["credential"] = Key(credential), ["service"] = Key(service), ["code"] = "code-1", ["scope"] = "default" });

        Assert.NotNull((await daos["oauth2_tokens"].SelectAsync(Key(token), DaoOptions.Default, Token)).Value);
        Assert.NotNull((await daos["oauth2_authorization_codes"].SelectAsync(Key(code), DaoOptions.Default, Token)).Value);
        var deleted = await daos["services"].DeleteAsync(Key(service), DaoOptions.Default, Token);

        Assert.Null(deleted.Error);
        Assert.Null((await daos["services"].SelectAsync(Key(service), DaoOptions.Default, Token)).Value);
        Assert.Null((await daos["oauth2_tokens"].SelectAsync(Key(token), DaoOptions.Default, Token)).Value);
        Assert.Null((await daos["oauth2_authorization_codes"].SelectAsync(Key(code), DaoOptions.Default, Token)).Value);
    }

    [Fact]
    public async Task Token_cache_keys_hash_the_standard_key()
    {
        var daos = await RegistryAsync();

        var key = daos["oauth2_tokens"].CacheKey(new JsonObject { ["access_token"] = "abc" });

        Assert.StartsWith("oauth2_tokens:", key, StringComparison.Ordinal);
        Assert.Equal("oauth2_tokens:".Length + 40, key.Length);
    }

    private async Task<DaoRegistry> RegistryAsync()
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        var definition = new OAuth2Definition();
        var schemas = EntitySchemas.Build(new EntitySchemaOptions { Plugins = new PluginSchemaSet([new PluginSchema(definition.Name, definition.Schema, definition.Entities)]) });
        return await DaoRegistry.CreateAsync(connector, schemas, [.. EntitySchemas.CoreEntityNames, .. _oauth2Entities], TimeProvider.System, null, Token);
    }

    private static async Task<string> InsertAsync(DaoRegistry daos, string entity, JsonObject values)
    {
        var inserted = await daos[entity].InsertAsync(values, DaoOptions.Default, Token);
        Assert.Null(inserted.Error);
        return inserted.Value!["id"]!.GetValue<string>();
    }

    private static JsonObject Key(string id) => new() { ["id"] = id };

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
