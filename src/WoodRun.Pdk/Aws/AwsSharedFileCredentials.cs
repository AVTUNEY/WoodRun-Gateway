namespace WoodRun.Pdk.Aws;

internal sealed class AwsSharedFileCredentials(AwsEnvironment environment, TimeProvider time) : IAwsCredentialSource
{
    private const string DefaultProfile = "default";
    private const string ProfileSectionPrefix = "profile ";

    public ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken)
    {
        var values = Load();
        var accessKey = values.GetValueOrDefault("aws_access_key_id");
        var sessionToken = values.GetValueOrDefault("aws_session_token");
        if (accessKey is null && sessionToken is null)
        {
            return ValueTask.FromResult(AwsCredentialResult.Fail("no credentials found"));
        }

        var credentials = new AwsCredentials(accessKey ?? "", values.GetValueOrDefault("aws_secret_access_key"), sessionToken, time.GetUtcNow() + AwsCredentials.StaticLifetime);
        return ValueTask.FromResult(AwsCredentialResult.Ok(credentials));
    }

    private IReadOnlyDictionary<string, string> Load()
    {
        var profile = environment.Get("AWS_PROFILE") ?? DefaultProfile;
        if (environment.ReadFile(environment.Get("AWS_SHARED_CREDENTIALS_FILE") ?? "~/.aws/credentials") is { } credentials)
        {
            return AwsIniFile.Read(credentials, profile);
        }

        var section = profile == DefaultProfile ? profile : ProfileSectionPrefix + profile;
        return environment.ReadFile(environment.Get("AWS_CONFIG_FILE") ?? "~/.aws/config") is { } config ? AwsIniFile.Read(config, section) : new Dictionary<string, string>();
    }
}
