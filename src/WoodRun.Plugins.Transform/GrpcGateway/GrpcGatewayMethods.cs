namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static class GrpcGatewayMethods
{
    public static string Lower(string method) => method switch
    {
        "GET" => "get",
        "POST" => "post",
        "PUT" => "put",
        "PATCH" => "patch",
        "DELETE" => "delete",
        "HEAD" => "head",
        _ => method.ToLowerInvariant(),
    };
}
