using System.Collections;

namespace WoodRun.Configuration;

public sealed class ProcessEnvironmentVariables : IEnvironmentVariables
{
    public IReadOnlyDictionary<string, string> ReadAll()
    {
        var variables = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in System.Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string name && entry.Value is string value)
            {
                variables[name] = value;
            }
        }

        return variables;
    }
}
