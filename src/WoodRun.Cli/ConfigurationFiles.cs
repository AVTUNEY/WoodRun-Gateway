using WoodRun.Configuration;

namespace WoodRun.Cli;

public static class ConfigurationFiles
{
    public static ConfigurationLoadResult Load(string? path, ReferenceMode references = ReferenceMode.KeepUnresolved) => new WoodRunConfigurationLoader().Load(path, references: references);

    public static string Describe(ConfigurationLoadResult result) =>
        string.Join(Environment.NewLine, result.Errors.IsEmpty ? ["invalid configuration"] : result.Errors);
}
