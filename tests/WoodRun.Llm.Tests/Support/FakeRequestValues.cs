using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Tests.Support;

internal sealed class FakeRequestValues : ILlmRequestValues
{
    private static readonly Dictionary<string, string> _headers = new() { ["from_header_1"] = "header_value_here_1", ["from_header_2"] = "header_value_here_2" };
    private static readonly Dictionary<string, string> _captures = new() { ["uri_cap_1"] = "cap_value_here_1", ["uri_cap_2"] = "cap_value_here_2" };
    private static readonly Dictionary<string, string> _query = new() { ["arg_1"] = "arg_value_here_1", ["arg_2"] = "arg_value_here_2" };

    public string? GetHeader(string name) => _headers.GetValueOrDefault(name);

    public string? GetUriCapture(string name) => _captures.GetValueOrDefault(name);

    public string? GetQueryArgument(string name) => _query.GetValueOrDefault(name);
}
