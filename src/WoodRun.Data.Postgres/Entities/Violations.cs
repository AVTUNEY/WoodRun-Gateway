using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Entities;

internal static class Violations
{
    public static DaoError Of(string field, string message)
    {
        var tree = new ErrorTree();
        tree.Set(field, message);
        return DaoError.SchemaViolation(tree);
    }
}
