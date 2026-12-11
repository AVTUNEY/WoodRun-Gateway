using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Validation;

internal sealed partial class AdminGuiPathCheck : IConfigurationCheck
{
    private const string Property = "admin_gui_path";

    public void Check(ValidationContext context)
    {
        if (context.Values.GetString(Property) is not { } path)
        {
            return;
        }

        if (!path.StartsWith('/'))
        {
            context.AddError("admin_gui_path must start with a slash ('/')");
        }

        if (TrailingSlash().IsMatch(path))
        {
            context.AddError("admin_gui_path must not end with a slash ('/')");
        }

        if (InvalidCharacter().IsMatch(path))
        {
            context.AddError("admin_gui_path can only contain letters, digits, hyphens ('-'), underscores ('_'), and slashes ('/')");
        }

        if (ContinuousSlashes().IsMatch(path))
        {
            context.AddError("admin_gui_path must not contain continuous slashes ('/')");
        }
    }

    [GeneratedRegex("^/.+/$", RegexOptions.Singleline)]
    private static partial Regex TrailingSlash();

    [GeneratedRegex("[^A-Za-z0-9_/-]")]
    private static partial Regex InvalidCharacter();

    [GeneratedRegex("/{2,}")]
    private static partial Regex ContinuousSlashes();
}
