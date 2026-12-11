using System.Text.Json.Nodes;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.GrpcWeb;

public sealed class GrpcWebFixture : IAsyncLifetime
{
    internal const string MockHost = "grpc_mock.example";
    internal const string OriginHost = "origin.example";
    internal const string AllowedOrigin = "https://origin.test";

    private GrpcTargetUpstream? _target;
    private GrpcTargetUpstream? _echo;
    private GrpcProxy? _proxy;

    internal GrpcProxy Proxy => _proxy!;

    public async ValueTask InitializeAsync()
    {
        _target = await GrpcTargetUpstream.StartAsync();
        _echo = await GrpcTargetUpstream.StartEchoAsync();
        var both = new JsonArray("http", "https");
        var grpc = GrpcDeclarative.Service("grpc", $"grpc://127.0.0.1:{_target.Port}",
            GrpcDeclarative.Route("root", new JsonObject { ["protocols"] = both.DeepClone(), ["paths"] = new JsonArray("/") }, Plugin(passStrippedPath: false)),
            GrpcDeclarative.Route("prefix", new JsonObject { ["protocols"] = both.DeepClone(), ["paths"] = new JsonArray("/prefix") }, Plugin(passStrippedPath: true)),
            GrpcDeclarative.Route("origin", new JsonObject { ["hosts"] = new JsonArray(OriginHost) },
                GrpcDeclarative.Plugin("grpc-web", new JsonObject { ["proto"] = GrpcFixtureFiles.Path("hello.proto"), ["allow_origin_header"] = AllowedOrigin })));
        var mock = GrpcDeclarative.Service("mock_grpc_service", $"http://127.0.0.1:{_echo.Port}",
            GrpcDeclarative.Route("mock", new JsonObject { ["protocols"] = new JsonArray("http"), ["hosts"] = new JsonArray(MockHost), ["preserve_host"] = true },
                GrpcDeclarative.Plugin("grpc-web", [])));
        _proxy = await GrpcProxy.StartAsync(GrpcDeclarative.Config(grpc, mock));
    }

    public async ValueTask DisposeAsync()
    {
        await (_proxy?.DisposeAsync() ?? ValueTask.CompletedTask);
        await (_echo?.DisposeAsync() ?? ValueTask.CompletedTask);
        await (_target?.DisposeAsync() ?? ValueTask.CompletedTask);
    }

    private static JsonObject Plugin(bool passStrippedPath)
    {
        var config = new JsonObject { ["proto"] = GrpcFixtureFiles.Path("hello.proto") };
        if (passStrippedPath)
        {
            config["pass_stripped_path"] = true;
        }

        return GrpcDeclarative.Plugin("grpc-web", config);
    }
}
