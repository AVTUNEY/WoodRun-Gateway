namespace WoodRun.Schema.Tests.Entities.Services;

public sealed partial class ServicesTests
{
    [Fact(DisplayName = "validates a valid service")]
    public void Validates_a_valid_service()
    {
        var services = ServicesFixture.Create();
        var service = EntityTestSchemas.Insert(services, $$"""
            {
              "id": "{{ServicesFixture.AValidUuid}}", "name": "my_service", "protocol": "http", "host": "example.com",
              "port": 80, "path": "/foo", "connect_timeout": 50, "write_timeout": 100, "read_timeout": 100
            }
            """);

        ErrorAssert.Valid(services.Validate(service));
    }

    [Fact(DisplayName = "null protocol produces error")]
    public void Null_protocol_produces_error()
    {
        var result = EntityTestSchemas.InsertAndValidate(ServicesFixture.Create(), """{"protocol": null}""");

        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!["protocol"]);
    }

    [Fact(DisplayName = "null protocol produces error on update")]
    public void Null_protocol_produces_error_on_update()
    {
        var services = ServicesFixture.Create();
        var service = services.ProcessAutoFields(TestJson.Object("""{"protocol": null}"""), ProcessContext.Update).Data!;

        var result = services.ValidateUpdate(service);
        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!["protocol"]);
    }

    [Fact(DisplayName = "invalid protocol produces error")]
    public void Invalid_protocol_produces_error()
    {
        var result = EntityTestSchemas.InsertAndValidate(ServicesFixture.Create(), """{"protocol": "ftp"}""");

        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!["protocol"]);
    }

    [Fact(DisplayName = "missing host produces error")]
    public void Missing_host_produces_error()
    {
        var result = EntityTestSchemas.InsertAndValidate(ServicesFixture.Create(), "{}");

        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!["host"]);
    }

    [Fact(DisplayName = "invalid retries produces error")]
    public void Invalid_retries_produces_error()
    {
        var services = ServicesFixture.Create();

        var result = EntityTestSchemas.InsertAndValidate(services, """{"retries": -1}""");
        Assert.NotNull(result.Errors!["retries"]);

        result = EntityTestSchemas.InsertAndValidate(services, """{"retries": 10000000000}""");
        Assert.NotNull(result.Errors!["retries"]);
    }

    [Fact(DisplayName = "produces defaults")]
    public void Produces_defaults()
    {
        var services = ServicesFixture.Create();
        var service = EntityTestSchemas.Insert(services, """{"host": "www.example.com"}""");

        ErrorAssert.Valid(services.Validate(service));
        Assert.Matches(UuidShape(), (string)service["id"]!);
        Assert.True(service.ContainsKey("name") && service["name"] is null);
        TestJson.Equal("\"http\"", service["protocol"]);
        TestJson.Equal("\"www.example.com\"", service["host"]);
        TestJson.Equal("80", service["port"]);
        Assert.True(service.ContainsKey("path") && service["path"] is null);
        TestJson.Equal("5", service["retries"]);
        TestJson.Equal("60000", service["connect_timeout"]);
        TestJson.Equal("60000", service["write_timeout"]);
        TestJson.Equal("60000", service["read_timeout"]);
    }

    [GeneratedRegex(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z")]
    internal static partial Regex UuidShape();
}
