using System.Text.Json.Serialization;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

internal sealed record BotDetectionReload([property: JsonPropertyName("config")] string Config);
