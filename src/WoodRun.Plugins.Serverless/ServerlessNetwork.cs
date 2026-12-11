using WoodRun.Pdk.Aws;

namespace WoodRun.Plugins.Serverless;

public sealed record ServerlessNetwork
{
    public static ServerlessNetwork Default { get; } = new();

    public Func<SocketsHttpConnectionContext, CancellationToken, ValueTask<Stream>>? Connect { get; init; }

    internal AwsNetwork ToAws() => new() { Connect = Connect };
}
