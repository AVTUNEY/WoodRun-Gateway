using WoodRun.Configuration.Tls;

namespace WoodRun.Configuration.Validation;

internal static class InlineMaterial
{
    public static string Certificate(ValidationContext context, string property, string value)
    {
        if (context.FileSystem.Exists(value))
        {
            return value;
        }

        var decoded = Base64Text.TryDecode(value);
        if (!PemMaterial.IsCertificate(decoded))
        {
            context.AddError($"{property}: failed loading certificate from {decoded}");
        }

        return decoded;
    }

    public static string Key(ValidationContext context, string property, string value)
    {
        if (context.FileSystem.Exists(value))
        {
            return value;
        }

        var decoded = Base64Text.TryDecode(value);
        if (!PemMaterial.IsKey(decoded))
        {
            context.AddError($"{property}: failed loading key from {decoded}");
        }

        return decoded;
    }
}
