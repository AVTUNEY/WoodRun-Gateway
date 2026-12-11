using System.Text.Json.Nodes;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.GrpcGateway;

public sealed class GrpcGatewayFixture : IAsyncLifetime
{
    internal const string MockHost = "grpc_mock.example";
    internal const string NoProtoHost = "noproto.example";

    private GrpcTargetUpstream? _target;
    private GrpcTargetUpstream? _echo;
    private GrpcProxy? _proxy;

    internal GrpcProxy Proxy => _proxy!;

    public async ValueTask InitializeAsync()
    {
        _target = await GrpcTargetUpstream.StartAsync();
        _echo = await GrpcTargetUpstream.StartEchoAsync();
        var grpc = GrpcDeclarative.Service("grpc", $"grpc://127.0.0.1:{_target.Port}",
            GrpcDeclarative.Route("grpc", new JsonObject { ["protocols"] = new JsonArray("http", "https"), ["paths"] = new JsonArray("/") }, Plugin()),
            GrpcDeclarative.Route("noproto", new JsonObject { ["hosts"] = new JsonArray(NoProtoHost) }, GrpcDeclarative.Plugin("grpc-gateway", [])));
        var mock = GrpcDeclarative.Service("mock_grpc_service", $"http://127.0.0.1:{_echo.Port}",
            GrpcDeclarative.Route("mock", new JsonObject { ["protocols"] = new JsonArray("http"), ["hosts"] = new JsonArray(MockHost), ["preserve_host"] = true }, Plugin()));
        _proxy = await GrpcProxy.StartAsync(GrpcDeclarative.Config(grpc, mock));
    }

    public async ValueTask DisposeAsync()
    {
        await (_proxy?.DisposeAsync() ?? ValueTask.CompletedTask);
        await (_echo?.DisposeAsync() ?? ValueTask.CompletedTask);
        await (_target?.DisposeAsync() ?? ValueTask.CompletedTask);
    }

    private static JsonObject Plugin() =>
        GrpcDeclarative.Plugin("grpc-gateway", new JsonObject { ["proto"] = GrpcFixtureFiles.Path("targetservice.proto") });
}
