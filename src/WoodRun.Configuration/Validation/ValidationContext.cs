using WoodRun.Configuration.Building;
using WoodRun.Configuration.Files;

namespace WoodRun.Configuration.Validation;

internal sealed class ValidationContext(ConfigurationTable values, IConfigurationFileSystem fileSystem)
{
    public ConfigurationTable Values { get; } = values;

    public IConfigurationFileSystem FileSystem { get; } = fileSystem;

    public List<string> Errors { get; } = [];

    public List<string> Warnings { get; } = [];

    public void AddError(string message) => Errors.Add(message);
}
