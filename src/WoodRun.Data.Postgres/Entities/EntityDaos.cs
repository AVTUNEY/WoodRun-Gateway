using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Entities;

internal static class EntityDaos
{
    private const string Snis = "snis";
    private const string Routes = "routes";

    public static IEntityDao Decorate(EntityDao dao, IReadOnlyDictionary<string, EntityDao> daos, PostgresConnector connector) => dao.Name switch
    {
        TargetDao.EntityName => new TargetDao(dao),
        CertificateDao.EntityName when daos.TryGetValue(Snis, out var snis) => new CertificateDao(dao, snis),
        CaCertificateDao.EntityName => new CaCertificateDao(dao, connector),
        TagDao.EntityName => new TagDao(dao, connector),
        PluginDao.EntityName when daos.TryGetValue(Routes, out var routes) => new PluginDao(dao, routes),
        OAuth2TokenDao.EntityName => new OAuth2TokenDao(dao),
        _ => dao,
    };
}
