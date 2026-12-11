using System.Globalization;

namespace WoodRun.Core.Lua;

public static class LuaNumberText
{
    private const string NumberFormat = "G14";

    public static string Format(double value)
    {
        if (double.IsNaN(value))
        {
            return double.IsNegative(value) ? "-nan" : "nan";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "inf" : "-inf";
        }

        if (value == 0)
        {
            return double.IsNegative(value) ? "-0" : "0";
        }

        return value.ToString(NumberFormat, CultureInfo.InvariantCulture).Replace('E', 'e');
    }
}
