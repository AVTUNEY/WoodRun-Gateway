using System.Collections.Frozen;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Validation;

internal sealed class HeaderCheck : IConfigurationCheck
{
    private const string Off = "off";

    public void Check(ValidationContext context)
    {
        CheckTokens(context, "headers", HeaderNames.Downstream);
        CheckTokens(context, "headers_upstream", HeaderNames.Upstream);
    }

    private static void CheckTokens(ValidationContext context, string property, FrozenDictionary<string, string> knownHeaders)
    {
        foreach (var token in context.Values.GetList(property))
        {
            if (token != Off && !knownHeaders.ContainsKey(token.ToLowerInvariant()))
            {
                context.AddError($"{property}: invalid entry '{token}'");
            }
        }
    }
}
