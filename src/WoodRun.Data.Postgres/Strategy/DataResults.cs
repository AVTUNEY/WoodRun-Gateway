using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Strategy;

public static class DataResults
{
    public static DataResult<T> Ok<T>(T? value) => new(value, null);

    public static DataResult<T> Fail<T>(DaoError error) => new(default, error);
}
