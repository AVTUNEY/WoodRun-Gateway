namespace WoodRun.Schema.Tests.ProcessAutoFields;

public sealed class ReferenceableFieldsTests
{
    private const string Phase5 = "vault reference resolution is Phase 5";

    [Fact(DisplayName = "dereference string type field", Skip = Phase5)]
    public void Dereference_string_type_field()
    {
    }

    [Fact(DisplayName = "dereference string type field (len_min=0)", Skip = Phase5)]
    public void Dereference_string_type_field_len_min0()
    {
    }

    [Fact(DisplayName = "dereference array type field", Skip = Phase5)]
    public void Dereference_array_type_field()
    {
    }

    [Fact(DisplayName = "dereference set type field", Skip = Phase5)]
    public void Dereference_set_type_field()
    {
    }

    [Fact(DisplayName = "dereference map type field", Skip = Phase5)]
    public void Dereference_map_type_field()
    {
    }
}
