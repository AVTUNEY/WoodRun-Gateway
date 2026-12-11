using WoodRun.Core;
using WoodRun.Core.Routing;

namespace WoodRun.Schema.Tests.Entities.Routes;

internal static class RoutesFixture
{
    public const string AValidUuid = "cbb297c0-a956-486d-ad1d-f9b42df9465a";
    public const string AnotherUuid = "64a8670b-900f-44e7-a900-6ec7ef5aa4d3";
    public const string ServiceId = "a4fbd24e-6a52-4937-bd78-2536713072d2";

    public static TheoryData<RouterFlavor> AllFlavors { get; } =
        [RouterFlavor.Traditional, RouterFlavor.TraditionalCompatible, RouterFlavor.Expressions];

    public static TheoryData<RouterFlavor> AtcFlavors { get; } = [RouterFlavor.TraditionalCompatible, RouterFlavor.Expressions];

    public static EntitySchema Routes(RouterFlavor flavor) => EntityTestSchemas.Routes(flavor);

    public static ValidationResult Validate(RouterFlavor flavor, string json) => Routes(flavor).Validate(TestJson.Object(json));

    public static ValidationResult Validate(RouterFlavor flavor, JsonObject route) => Routes(flavor).Validate(route);

    public static ValidationResult InsertAndValidate(RouterFlavor flavor, string json) => InsertAndValidate(flavor, TestJson.Object(json));

    public static ValidationResult InsertAndValidate(RouterFlavor flavor, JsonObject route)
    {
        var routes = Routes(flavor);
        return routes.Validate(EntityTestSchemas.Insert(routes, route));
    }

    public static string ExpressionSuffix(RouterFlavor flavor) => flavor == RouterFlavor.Expressions ? ", 'expression'" : "";

    public static JsonObject HttpRoute(string field, JsonNode value) => new()
    {
        ["protocols"] = new JsonArray("http"),
        ["service"] = new JsonObject { ["id"] = AValidUuid },
        ["methods"] = new JsonArray(),
        ["hosts"] = new JsonArray(),
        ["paths"] = new JsonArray(),
        [field] = value,
    };
}
