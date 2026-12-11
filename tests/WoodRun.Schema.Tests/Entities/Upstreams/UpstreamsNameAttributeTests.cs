namespace WoodRun.Schema.Tests.Entities.Upstreams;

public sealed class UpstreamsNameAttributeTests
{
    [Fact(DisplayName = "requires a valid name with no port")]
    public void Requires_a_valid_name_with_no_port()
    {
        ErrorAssert.Equal("""{"name": "required field missing"}""", UpstreamsFixture.Validate("{}"));
        ErrorAssert.Equal(
            """{"name": "Invalid name ('123.123.123.123'); no ip addresses allowed"}""",
            UpstreamsFixture.Validate("""{"name": "123.123.123.123"}"""));
        ErrorAssert.Equal(
            """{"name": "Invalid name ('\\\\bad\\\\////name////'); must be a valid hostname"}""",
            UpstreamsFixture.Validate("""{"name": "\\\\bad\\\\////name////"}"""));
        ErrorAssert.Equal("""{"name": "Invalid name ('name:80'); no port allowed"}""", UpstreamsFixture.Validate("""{"name": "name:80"}"""));
    }

    [Fact(DisplayName = "accepts valid names")]
    public void Accepts_valid_names() => ErrorAssert.Valid(UpstreamsFixture.Validate("""{"name": "valid.host.name"}"""));
}
