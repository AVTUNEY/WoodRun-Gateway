namespace WoodRun.Declarative.Flattening;

internal sealed record ErrorLocation(string? ParentEntity, int ParentIndex, string Entity, int Index);
