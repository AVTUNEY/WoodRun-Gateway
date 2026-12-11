using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.KeyAuth;

internal sealed record ParsedBody(JsonObject Values, bool Parsed);
