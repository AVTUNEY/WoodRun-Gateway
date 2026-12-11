using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Aws;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Serverless.AwsLambda;

public sealed class AwsLambdaDefinition(PluginServices services, AwsEnvironment? environment = null, ServerlessNetwork? network = null) : IPluginDefinition
{
    private const string LogCategory = "WoodRun.Plugins.Serverless.AwsLambda";

    private readonly AwsLambdaClients _clients = new(new AwsCredentialSources(environment ?? AwsEnvironment.Process, (network ?? ServerlessNetwork.Default).ToAws(), services.TimeProvider));

    public string Name => AwsLambdaSchema.Name;

    public int Priority => 750;

    public SchemaDefinition Schema => AwsLambdaSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(ServerlessJsonContext.Default.AwsLambdaConfig);
        return new AwsLambdaPlugin(config, _clients, setup.Services, setup.Services.LoggerFactory.CreateLogger(LogCategory));
    }
}
