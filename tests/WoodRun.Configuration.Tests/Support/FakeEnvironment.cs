namespace WoodRun.Configuration.Tests.Support;

internal sealed class FakeEnvironment : IEnvironmentVariables
{
    private readonly Dictionary<string, string> _variables = new(StringComparer.Ordinal);

    public FakeEnvironment Set(string name, string value)
    {
        _variables[name] = value;
        return this;
    }

    public IReadOnlyDictionary<string, string> ReadAll() => new Dictionary<string, string>(_variables, StringComparer.Ordinal);
}
