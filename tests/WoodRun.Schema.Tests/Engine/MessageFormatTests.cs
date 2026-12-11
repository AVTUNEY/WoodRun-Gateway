using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Tests.Engine;

public sealed class MessageFormatTests
{
    [Theory]
    [InlineData(5.0, "5")]
    [InlineData(5.5, "5.5")]
    [InlineData(0.1, "0.1")]
    [InlineData(-3.0, "-3")]
    [InlineData(1e15, "1e+15")]
    [InlineData(1e100, "1e+100")]
    [InlineData(1e-5, "1e-05")]
    [InlineData(123456789012345678.0, "1.2345678901235e+17")]
    [InlineData(double.PositiveInfinity, "inf")]
    [InlineData(double.NegativeInfinity, "-inf")]
    public void Numbers_print_like_lua_tostring(double value, string expected) =>
        Assert.Equal(expected, LuaFormat.Number(value));

    [Fact]
    public void Integer_directive_truncates_fractional_limits()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "n", Type = FieldType.Number, Between = new NumberRange(9.5, 20.5) }],
        });

        ErrorAssert.Equal("""{"n": "value should be between 9 and 20"}""", schema.Validate(TestJson.Object("""{"n": 30}""")));
    }

    [Fact]
    public void Gt_message_prints_the_limit_like_lua()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "n", Type = FieldType.Number, Gt = 0.5 }],
        });

        ErrorAssert.Equal("""{"n": "value must be greater than 0.5"}""", schema.Validate(TestJson.Object("""{"n": 0}""")));
    }

    [Fact]
    public void One_of_message_lists_numbers_like_lua()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "n", Type = FieldType.Integer, OneOf = [1, 2.5] }],
        });

        ErrorAssert.Equal("""{"n": "expected one of: 1, 2.5"}""", schema.Validate(TestJson.Object("""{"n": 3}""")));
    }

    [Fact]
    public void String_length_counts_utf8_bytes()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "s", Type = FieldType.String, LenMax = 2 }],
        });

        ErrorAssert.Equal("""{"s": "length must be at most 2"}""", schema.Validate(TestJson.Object("""{"s": "é!"}""")));
    }

    [Fact]
    public void Custom_entity_check_without_message_falls_back_to_the_check_description()
    {
        var schema = EntitySchema.Create(new SchemaDefinition
        {
            Fields = [new FieldDefinition { Name = "a", Type = FieldType.String }],
            EntityChecks = [new CustomEntityCheck(["a"], static _ => CheckResult.Fail())],
        });

        var result = schema.Validate(TestJson.Object("""{"a": "x"}"""));

        Assert.Equal(
            """failed entity check: custom_entity_check({ custom_entity_check = { field_sources = { "a" } } })""",
            Assert.Single(result.Errors!.EntityErrors));
    }
}
