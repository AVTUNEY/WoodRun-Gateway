using System.Collections.Frozen;
using WoodRun.Configuration.Building;
using WoodRun.Configuration.Files;
using WoodRun.Configuration.Merging;
using WoodRun.Configuration.Parsing;
using WoodRun.Configuration.Properties;
using WoodRun.Configuration.Validation;
using WoodRun.Configuration.Vaults;

namespace WoodRun.Configuration;

public sealed class WoodRunConfigurationLoader
{
    private const string VaultsProperty = "vaults";

    private readonly IEnvironmentVariables _environment;
    private readonly IConfigurationFileSystem _fileSystem;

    public WoodRunConfigurationLoader()
        : this(new ProcessEnvironmentVariables())
    {
    }

    public WoodRunConfigurationLoader(IEnvironmentVariables environment)
        : this(environment, new PhysicalConfigurationFileSystem(Directory.GetCurrentDirectory()))
    {
    }

    internal WoodRunConfigurationLoader(IEnvironmentVariables environment, IConfigurationFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(fileSystem);
        _environment = environment;
        _fileSystem = fileSystem;
    }

    public ConfigurationLoadResult Load(string? path = null, IReadOnlyDictionary<string, ConfigurationValue>? overrides = null, ReferenceMode references = ReferenceMode.KeepUnresolved)
    {
        var fileValues = ReadConfigurationFile(path, out var fileError);
        if (fileValues is null)
        {
            return ConfigurationLoadResult.Failure(fileError ?? string.Empty);
        }

        var merge = ConfigurationMerger.Merge(fileValues, new EnvironmentOverrides(_environment.ReadAll()), overrides ?? FrozenDictionary<string, ConfigurationValue>.Empty);
        var values = merge.Values;
        var vaults = ValueParser.Parse(values[VaultsProperty], PropertyKind.Array) is ListValue list ? list.Items : [];
        var loadedVaults = LoadedNames.Resolve(vaults, KnownNames.BundledVaults);
        var collected = VaultReferenceCollector.Collect(values);
        if (ConfigurationReferences.Resolve(values, collected, loadedVaults, _environment.ReadAll(), references) is { } referenceError)
        {
            return ConfigurationLoadResult.Failure(referenceError);
        }
        var context = new ValidationContext(values, _fileSystem);
        PropertyValidator.Validate(context);
        if (context.Errors.Count > 0)
        {
            return ConfigurationLoadResult.Failure(context.Errors);
        }

        return new ConfigurationAssembler(values, _fileSystem).Assemble(merge, context.Warnings, collected, loadedVaults);
    }

    private OrderedDictionary<string, string>? ReadConfigurationFile(string? path, out string? error)
    {
        error = null;
        if (path is not null && !_fileSystem.Exists(path))
        {
            error = "no file at: " + path;
            return null;
        }

        path ??= KnownNames.DefaultConfigurationPaths.FirstOrDefault(_fileSystem.Exists);
        if (path is null)
        {
            return new OrderedDictionary<string, string>(StringComparer.Ordinal);
        }

        var content = _fileSystem.TryReadAllText(path, out var readError);
        if (content is null)
        {
            error = "could not load config file: " + readError;
            return null;
        }

        return ConfigurationFileParser.Parse(content);
    }
}
