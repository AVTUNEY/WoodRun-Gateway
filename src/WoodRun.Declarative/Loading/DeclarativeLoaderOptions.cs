using WoodRun.Schema.Entities;

namespace WoodRun.Declarative.Loading;

public sealed record DeclarativeLoaderOptions
{
    public static DeclarativeLoaderOptions Default { get; } = new();

    public EntitySchemaOptions Schemas { get; init; } = EntitySchemaOptions.Default;

    public bool Partial { get; init; }
}
