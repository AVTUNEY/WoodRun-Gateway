using System.Globalization;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Errors;

internal static class PrettyErrorText
{
    private const string Indent = "  ";

    public static string Format(ErrorTree errors) => Format(errors, "", "");

    private static string Format(ErrorTree errors, string item, string indent)
    {
        var lines = new List<string>();
        foreach (var (key, value) in errors.Entries)
        {
            var prettyKey = key.IsIndex
                ? string.Create(CultureInfo.InvariantCulture, $"- in entry {key.Index} of '{item}'")
                : $"in '{key.Name}'";
            if (value is ErrorTree nested)
            {
                lines.Add(indent + prettyKey + ":");
                lines.Add(Format(nested, key.ToString(), indent + Indent));
            }
            else
            {
                lines.Add(indent + prettyKey + ": " + value);
            }
        }

        return string.Join('\n', lines);
    }
}
