namespace WoodRun.Pdk.Tracing;

public static class TraceFormats
{
    public const string W3c = "w3c";
    public const string B3 = "b3";
    public const string B3Single = "b3-single";
    public const string Jaeger = "jaeger";
    public const string Ot = "ot";
    public const string Datadog = "datadog";
    public const string Aws = "aws";
    public const string Gcp = "gcp";
    public const string Instana = "instana";
    public const string Preserve = "preserve";
    public const string Ignore = "ignore";

    public static IReadOnlyList<string> Extractors { get; } = [B3, W3c, Jaeger, Ot, Datadog, Aws, Gcp, Instana];

    public static IReadOnlyList<string> Injectors { get; } = [B3, W3c, Jaeger, Ot, Datadog, Aws, Gcp, Instana, B3Single];
}
