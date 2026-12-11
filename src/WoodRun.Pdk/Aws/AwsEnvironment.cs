namespace WoodRun.Pdk.Aws;

public sealed class AwsEnvironment(Func<string, string?> variables, Func<string, string?> readFile)
{
    private const string RegionalEndpoints = "regional";
    private const string FalseText = "false";

    public static AwsEnvironment Process { get; } = new(Environment.GetEnvironmentVariable, ReadExistingFile);

    public string? Region => Get("AWS_REGION") ?? Get("AWS_DEFAULT_REGION");

    public string StsRegionalEndpoints => Get("AWS_STS_REGIONAL_ENDPOINTS") ?? RegionalEndpoints;

    public bool UsesRegionalStsEndpoints => StsRegionalEndpoints == RegionalEndpoints;

    public bool IsInstanceMetadataDisabled => (Get("AWS_EC2_METADATA_DISABLED") ?? FalseText) != FalseText;

    public string? Get(string name) => variables(name);

    public string? ReadFile(string path) => readFile(ExpandHome(path));

    private string ExpandHome(string path)
    {
        if (!path.StartsWith('~'))
        {
            return path;
        }

        var home = Get("HOME") ?? Get("USERPROFILE") ?? (Get("HOMEDRIVE") + Get("HOMEPATH"));
        return home + path[1..];
    }

    private static string? ReadExistingFile(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
}
