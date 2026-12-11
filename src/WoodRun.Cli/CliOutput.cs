namespace WoodRun.Cli;

public sealed record CliOutput(TextWriter Out, TextWriter Error)
{
    public const int Success = 0;
    public const int Failure = 1;

    public static CliOutput Console { get; } = new(System.Console.Out, System.Console.Error);

    public void Log(string message) => Out.WriteLine(message);

    public int Fail(string message)
    {
        Error.WriteLine("Error: " + message);
        return Failure;
    }
}
