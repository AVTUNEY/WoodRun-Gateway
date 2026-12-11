using System.Reflection;

namespace WoodRun.Core;

public static class ProductVersion
{
    public static string Current { get; } = Read();

    private static string Read()
    {
        var version = typeof(ProductVersion).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "0.0.0";
        return version.Split('+')[0];
    }
}
