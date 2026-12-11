using WoodRun.Cli;
using WoodRun.Host.Commands;
using WoodRun.Host.Hosting;

return await new CliApplication(GatewayPlugins.Bundled.Schemas, new StartCommand()).RunAsync(args, CliOutput.Console);
