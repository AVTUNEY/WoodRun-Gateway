using System.Xml.Linq;

namespace WoodRun.Architecture.Tests;

public sealed record ProjectFile(string Name, string Directory, IReadOnlyList<string> References, IReadOnlyList<string> FrameworkReferences)
{
    public static IReadOnlyList<ProjectFile> AllUnder(string root) =>
        [.. System.IO.Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories).Select(Load)];

    private static ProjectFile Load(string path)
    {
        var document = XDocument.Load(path);
        var references = document.Descendants("ProjectReference")
            .Select(static element => Path.GetFileNameWithoutExtension((string)element.Attribute("Include")!))
            .ToList();
        var frameworks = document.Descendants("FrameworkReference")
            .Select(static element => (string)element.Attribute("Include")!)
            .ToList();
        return new(Path.GetFileNameWithoutExtension(path), Path.GetDirectoryName(path)!, references, frameworks);
    }
}
