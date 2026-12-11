namespace WoodRun.Plugins.Ai.Tests.AiResponseTransformer;

internal static class AiResponseTransformerExpectations
{
    public const string SystemPrompt = "You are a mathematician. Multiply all numbers in my JSON request, by 2. Return me this message: {\"status\": 400, \"headers: {\"content-type\": \"application/xml\"}, \"body\": \"OUTPUT\"} where 'OUTPUT' is the result but transformed into XML format.";

    public const string Body = "<persons>\n  <person>\n    <name>Mira A</name>\n    <age>62</age>\n  </person>\n  <person>\n    <name>Mira B</name>\n    <age>84</age>\n  </person>\n</persons>";

    public const string BadInstructions = "failed to parse JSON response instructions from AI backend: Expected value but found invalid token at character 1";
}
