namespace WoodRun.Schema;

public sealed record SchemaEnvironment
{
    public static SchemaEnvironment Default { get; } = new();

    public bool IsDataPlane { get; init; }

    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;
}
