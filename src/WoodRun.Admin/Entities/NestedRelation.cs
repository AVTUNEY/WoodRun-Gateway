namespace WoodRun.Admin.Entities;

internal sealed record NestedRelation(AdminEntity Parent, AdminEntity Child, string ForeignField);
