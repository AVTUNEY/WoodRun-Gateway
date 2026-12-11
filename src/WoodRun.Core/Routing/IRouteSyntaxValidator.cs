using System.Text.Json.Nodes;
using WoodRun.Core;

namespace WoodRun.Core.Routing;

public interface IRouteSyntaxValidator
{
    string? FindPathRegexError(string regex);

    RouteSyntaxResult ValidateRoute(JsonObject route, RouterFlavor flavor);
}
