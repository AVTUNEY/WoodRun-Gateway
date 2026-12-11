using System.Text.Json.Nodes;
using WoodRun.Core;
using WoodRun.Core.Routing;

namespace WoodRun.Schema.Entities.Routes;

internal sealed class DotNetRouteSyntaxValidator : IRouteSyntaxValidator
{
    public static DotNetRouteSyntaxValidator Instance { get; } = new();

    public string? FindPathRegexError(string regex) => PcreCompileMessages.FindCompileError(regex);

    public RouteSyntaxResult ValidateRoute(JsonObject route, RouterFlavor flavor) => RouteSyntaxResult.NoFields;
}
