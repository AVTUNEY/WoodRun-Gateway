using System.Globalization;

namespace WoodRun.Data.Postgres.Connection;

internal static class PostgresVersion
{
    private const int FirstSingleNumberMajor = 10;

    public static string MajorMinor(int versionNumber)
    {
        var major = versionNumber / 10000;
        return major < FirstSingleNumberMajor
            ? string.Create(CultureInfo.InvariantCulture, $"{major}.{versionNumber / 100 % 100}")
            : string.Create(CultureInfo.InvariantCulture, $"{major}.{versionNumber % 100}");
    }
}
