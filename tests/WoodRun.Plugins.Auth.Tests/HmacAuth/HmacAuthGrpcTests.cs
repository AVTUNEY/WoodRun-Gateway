using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthGrpcTests(HmacAccessFixture fixture) : IClassFixture<HmacAccessFixture>
{
    private const string Unauthenticated = "16";
    private const string Ok = "0";

    private static readonly string _date = HmacSigner.Date;

    [Fact(DisplayName = "rejects gRPC call without credentials")]
    public async Task Rejects_grpc_call_without_credentials() =>
        Assert.Equal(Unauthenticated, await HmacRequests.GrpcAsync(fixture.Gateway.Grpc));

    [Fact(DisplayName = "accepts authorized gRPC calls")]
    public async Task Accepts_authorized_grpc_calls()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{signature}\"";

        Assert.Equal(Ok, await HmacRequests.GrpcAsync(fixture.Gateway.Grpc, ("Date", _date), ("Authorization", authorization)));
    }

    [Fact(DisplayName = "accepts authorized gRPC calls with @request-target (HTTP/2 test), bug #3789")]
    public async Task Accepts_grpc_calls_signed_with_request_target()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date + "\n@request-target: post /hello.HelloService/SayHello");
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date @request-target\",signature=\"{signature}\"";

        Assert.Equal(Ok, await HmacRequests.GrpcAsync(fixture.Gateway.Grpc, ("Date", _date), ("Authorization", authorization)));
    }
}
