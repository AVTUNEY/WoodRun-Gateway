namespace WoodRun.Schema.Tests.Entities.Services;

public sealed class ServicesStreamContextTests
{
    [Fact(DisplayName = "'protocol' accepts 'tcp'")]
    public void Protocol_accepts_tcp() => ErrorAssert.Valid(ServicesFixture.Validate(Service("tcp")));

    [Fact(DisplayName = "'protocol' accepts 'tls'")]
    public void Protocol_accepts_tls() => ErrorAssert.Valid(ServicesFixture.Validate(Service("tls")));

    [Fact(DisplayName = "'protocol' accepts 'udp'")]
    public void Protocol_accepts_udp() => ErrorAssert.Valid(ServicesFixture.Validate(Service("udp")));

    [Fact(DisplayName = "'protocol' accepts 'grpc'")]
    public void Protocol_accepts_grpc() => ErrorAssert.Valid(ServicesFixture.Validate(Service("grpc")));

    [Fact(DisplayName = "'protocol' accepts 'grpcs'")]
    public void Protocol_accepts_grpcs() => ErrorAssert.Valid(ServicesFixture.Validate(Service("grpcs")));

    [Fact(DisplayName = "if 'protocol = tcp/tls/udp/grpc/grpcs', then 'path' is empty")]
    public void If_protocol_is_stream_or_grpc_then_path_is_empty()
    {
        foreach (var protocol in new[] { "tcp", "tls", "udp", "grpc", "grpcs" })
        {
            var service = Service(protocol);
            service["path"] = "/";

            var result = ServicesFixture.Validate(service);
            ErrorAssert.Invalid(result);
            Assert.Equal("value must be null", result.Errors!.GetMessage("path"));
        }
    }

    private static JsonObject Service(string protocol) => new()
    {
        ["protocol"] = protocol,
        ["host"] = "x.y",
        ["port"] = 80,
        ["enabled"] = true,
    };
}
