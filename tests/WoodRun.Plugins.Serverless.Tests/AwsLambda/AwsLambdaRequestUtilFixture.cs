namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaRequestUtilFixture : IAsyncLifetime
{
    private AwsLambdaHarness? _harness;

    internal AwsLambdaHarness Harness => _harness ?? throw new InvalidOperationException("not started");

    public async ValueTask InitializeAsync() => _harness = await AwsLambdaHarness.StartAsync(static port => AwsLambdaDeclarative.Config(
        ("gw.skipfile.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"awsgateway_compatible":true,"forward_request_body":true,"skip_large_bodies":true}""")),
        ("gw.readfile.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"awsgateway_compatible":true,"forward_request_body":true,"skip_large_bodies":false}""")),
        ("plain.skipfile.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"awsgateway_compatible":false,"forward_request_body":true,"skip_large_bodies":true}""")),
        ("plain.readfile.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"awsgateway_compatible":false,"forward_request_body":true,"skip_large_bodies":false}""")),
        ("base.sixtyfour.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"awsgateway_compatible":false,"forward_request_body":true,"skip_large_bodies":false}""")),
        ("notbase.sixtyfour.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"awsgateway_compatible":false,"forward_request_body":true,"skip_large_bodies":false,"base64_encode_body":false}""")),
        ("gw.serviceless.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"awsgateway_compatible":true,"forward_request_body":true,"skip_large_bodies":true}"""))));

    public async ValueTask DisposeAsync()
    {
        if (_harness is not null)
        {
            await _harness.DisposeAsync();
        }
    }
}
