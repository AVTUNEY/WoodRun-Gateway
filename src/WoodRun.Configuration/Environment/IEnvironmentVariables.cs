namespace WoodRun.Configuration;

public interface IEnvironmentVariables
{
    IReadOnlyDictionary<string, string> ReadAll();
}
