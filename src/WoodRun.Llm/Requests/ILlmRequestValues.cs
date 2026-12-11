namespace WoodRun.Llm.Requests;

public interface ILlmRequestValues
{
    string? GetHeader(string name);

    string? GetUriCapture(string name);

    string? GetQueryArgument(string name);
}
