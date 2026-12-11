using System.Text.Json.Nodes;
using WoodRun.Core;
using WoodRun.Core.Routing;
using WoodRun.Router.Atc.Semantics;
using WoodRun.Router.Transform;

namespace WoodRun.Router.Validation;

public sealed class AtcRouteSyntaxValidator(IRouteSyntaxValidator pathRegexes) : IRouteSyntaxValidator
{
    public string? FindPathRegexError(string regex) => pathRegexes.FindPathRegexError(regex);

    public RouteSyntaxResult ValidateRoute(JsonObject route, RouterFlavor flavor)
    {
        ArgumentNullException.ThrowIfNull(route);
        var fields = RouteJsonFields.From(route);
        var schema = fields.IsStream ? AtcSchema.Stream : AtcSchema.Http;
        var validation = AtcValidation.Run(RouteExpressions.Amended(fields), schema);
        return validation.IsValid ? new RouteSyntaxResult(validation.Fields, null) : RouteSyntaxResult.Fail(validation.Error!);
    }
}
