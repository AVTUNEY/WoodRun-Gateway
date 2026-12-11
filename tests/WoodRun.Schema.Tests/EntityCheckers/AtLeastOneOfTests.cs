namespace WoodRun.Schema.Tests.EntityCheckers;

public sealed class AtLeastOneOfTests
{
    [Fact(DisplayName = "runs check on invalid fields")]
    public void Runs_check_on_invalid_fields()
    {
        var result = CreateSchema().ValidateInsert(TestJson.Object("""{"a": 1}"""));

        ErrorAssert.Invalid(result);
        Assert.Equal(["at least one of these fields must be non-empty: 'd'"], result.Errors!.EntityErrors);
    }

    private static EntitySchema CreateSchema() =>
        EntitySchema.Create(new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "a", Type = FieldType.Number },
                new FieldDefinition { Name = "b", Type = FieldType.String },
                new FieldDefinition { Name = "c", Type = FieldType.String },
            ],
            EntityChecks = [new AtLeastOneOfCheck(["d"])],
        });
}
