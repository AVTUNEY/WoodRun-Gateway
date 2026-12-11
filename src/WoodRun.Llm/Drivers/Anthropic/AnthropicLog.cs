using Microsoft.Extensions.Logging;

namespace WoodRun.Llm.Drivers.Anthropic;

internal static partial class AnthropicLog
{
    [LoggerMessage(EventId = 7741, Level = LogLevel.Warning, Message = "invalid tool choice string: {Choice}, expected 'required', 'none', or 'auto'")]
    public static partial void InvalidToolChoiceString(ILogger logger, string choice);

    [LoggerMessage(EventId = 7742, Level = LogLevel.Warning, Message = "invalid tool choice table: {Choice}")]
    public static partial void InvalidToolChoiceTable(ILogger logger, string choice);

    [LoggerMessage(EventId = 7743, Level = LogLevel.Warning, Message = "invalid tool choice type: {Type}, expected string or table")]
    public static partial void InvalidToolChoiceType(ILogger logger, string type);
}
