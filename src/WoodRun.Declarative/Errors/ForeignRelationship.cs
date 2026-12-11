namespace WoodRun.Declarative.Errors;

internal sealed record ForeignRelationship(string Field, string Entity, string Reference);
