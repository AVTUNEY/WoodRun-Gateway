using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration.Validation;

internal sealed class RequestLimitCheck : IConfigurationCheck
{
    private const double Minimum = 1;
    private const double Maximum = 1000;

    private static readonly string[] _properties = ["lua_max_req_headers", "lua_max_resp_headers", "lua_max_uri_args", "lua_max_post_args"];

    public void Check(ValidationContext context)
    {
        foreach (var property in _properties)
        {
            if (context.Values.GetNumber(property) is { } limit && (limit is < Minimum or > Maximum || !LuaNumber.IsInteger(limit)))
            {
                context.AddError(property + " must be an integer between 1 and 1000");
            }
        }
    }
}
