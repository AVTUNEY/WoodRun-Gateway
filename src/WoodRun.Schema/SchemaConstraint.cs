namespace WoodRun.Schema;

public sealed record SchemaConstraint(EntitySchema Schema, string? FieldName = null, string? OnDelete = null);
