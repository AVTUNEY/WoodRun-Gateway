namespace WoodRun.Architecture.Tests;

public sealed class DependencyRulesTests
{
    private static readonly IReadOnlyList<ProjectFile> _projects = ProjectFile.AllUnder(RepositoryLayout.Src);

    [Fact]
    public void EverySourceProject_IsListedInTheDependencyRules()
    {
        var unknown = _projects.Where(static project => !AllowedDependencies.IsKnown(project.Name)).Select(static p => p.Name);

        Assert.Empty(unknown);
    }

    [Fact]
    public void ProjectReferences_FollowTheAllowedDirection()
    {
        var violations = _projects
            .SelectMany(static project => project.References
                .Where(reference => !AllowedDependencies.Allows(project.Name, reference))
                .Select(reference => $"{project.Name} -> {reference}"));

        Assert.Empty(violations);
    }

    [Fact]
    public void CoreLibraries_DoNotDependOnAspNetCore()
    {
        var violations = _projects
            .Where(static project => AllowedDependencies.AspNetFree.Contains(project.Name))
            .Where(static project => project.FrameworkReferences.Contains("Microsoft.AspNetCore.App"))
            .Select(static project => project.Name);

        Assert.Empty(violations);
    }
}
