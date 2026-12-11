using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Entities;

public sealed class OAuth2TokenDao(IEntityDao inner) : EntityDaoDecorator(inner)
{
    public const string EntityName = "oauth2_tokens";

    private const string Prefix = "oauth2_tokens:";

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "CA5350", Justification = "The cache key format is shared with the reference gateway's oauth2_tokens DAO, which hashes with SHA-1.")]
    public override string CacheKey(JsonObject entity) =>
        Prefix + Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(Inner.CacheKey(entity))));
}
