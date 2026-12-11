using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Admin.Status;

internal sealed record MemoryUnits(string Unit, int Scale)
{
    public const string DefaultUnit = "m";
    public const int DefaultScale = 2;

    private const string ScaleError = "scale must be equal or greater than 0";

    public static (MemoryUnits? Units, string? Error) Parse(string? unit, string? scaleText)
    {
        var requested = unit ?? DefaultUnit;
        var lower = requested.ToLowerInvariant();
        if (lower is "" or "b")
        {
            return (new MemoryUnits(lower, DefaultScale), null);
        }

        var scale = ParseScale(scaleText);
        if (scale < 0)
        {
            return (null, ScaleError);
        }

        return lower is "k" or "m" or "g"
            ? (new MemoryUnits(lower, (int)scale), null)
            : (null, $"invalid unit '{requested}' (expected 'k/K', 'm/M', or 'g/G')");
    }

    public JsonNode Format(long bytes) => Unit switch
    {
        "k" => Scaled(bytes, 1L << 10, "KiB"),
        "m" => Scaled(bytes, 1L << 20, "MiB"),
        "g" => Scaled(bytes, 1L << 30, "GiB"),
        _ => JsonValue.Create(bytes),
    };

    private JsonValue Scaled(long bytes, long divisor, string suffix) =>
        JsonValue.Create(((double)bytes / divisor).ToString("F" + Scale.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) + " " + suffix);

    private static double ParseScale(string? text) =>
        text is not null && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale) ? scale : DefaultScale;
}
