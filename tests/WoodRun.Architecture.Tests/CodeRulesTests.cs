namespace WoodRun.Architecture.Tests;

public sealed class CodeRulesTests
{
    private static readonly string[] _requiredPluginFiles = ["{0}Definition.cs", "{0}Plugin.cs", "{0}Config.cs", "{0}Schema.cs"];

    [Fact]
    public void SourceAndTestFiles_ContainNoComments()
    {
        var violations = RepositoryLayout.SourceFiles(RepositoryLayout.Src)
            .Concat(RepositoryLayout.SourceFiles(RepositoryLayout.Tests))
            .SelectMany(static file => CommentScanner.FindCommentLines(File.ReadAllText(file))
                .Select(line => $"{RepositoryLayout.Relative(file)}:{line}"));

        Assert.Empty(violations);
    }

    [Fact]
    public void PluginFolders_FollowTheTemplate()
    {
        var violations = Directory.EnumerateDirectories(RepositoryLayout.Src, AllowedDependencies.PluginProjectPrefix + "*")
            .Where(static group => AllowedDependencies.IsPluginGroup(Path.GetFileName(group)))
            .SelectMany(static group => Directory.EnumerateDirectories(group))
            .Where(static folder => Path.GetFileName(folder) is not ("bin" or "obj"))
            .SelectMany(MissingTemplateFiles);

        Assert.Empty(violations);
    }

    private static IEnumerable<string> MissingTemplateFiles(string pluginFolder)
    {
        var pluginName = Path.GetFileName(pluginFolder);
        return _requiredPluginFiles
            .Select(pattern => string.Format(System.Globalization.CultureInfo.InvariantCulture, pattern, pluginName))
            .Where(file => !File.Exists(Path.Combine(pluginFolder, file)))
            .Select(file => $"{RepositoryLayout.Relative(pluginFolder)} is missing {file}");
    }
}
