using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Strategy;

public readonly record struct DataResult<T>(T? Value, DaoError? Error);
