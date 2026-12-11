namespace WoodRun.Plugins.Serverless.AwsLambda;

public sealed class AwsLambdaInvocationException : Exception
{
    public AwsLambdaInvocationException()
    {
    }

    public AwsLambdaInvocationException(string message)
        : base(message)
    {
    }

    public AwsLambdaInvocationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
