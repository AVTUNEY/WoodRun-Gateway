using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.Validate;

public sealed class ValidateWorkspaceTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts a workspace name and defaults it")]
    public void Accepts_a_workspace_name_and_defaults_it()
    {
        DeclarativeTestKit.Valid(_loader.Schema.Validate(DeclarativeTestKit.Yaml("_format_version: \"3.0\"\n_workspace: team-a")));
        var processed = _loader.Schema.ProcessAutoFields(DeclarativeTestKit.Yaml("_format_version: \"3.0\""), ProcessContext.Insert);
        Assert.Equal("default", processed.Data!["_workspace"]!.GetValue<string>());
    }

    [Fact(DisplayName = "keeps meta fields out of the entities")]
    public void Keeps_meta_fields_out_of_the_entities()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("_format_version: \"3.0\"\n_comment: hello"));

        Assert.Equal("3.0", result.Meta!["_format_version"]!.GetValue<string>());
        Assert.True(result.Meta["_transform"]!.GetValue<bool>());
        Assert.Equal("hello", result.Meta["_comment"]!.GetValue<string>());
        Assert.Empty(result.Entities!);
    }
}
