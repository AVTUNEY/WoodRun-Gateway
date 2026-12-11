using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.Tests.RequestTransformer;

public sealed class LuaTemplateTests
{
    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("$(nothing)", "")]
    [InlineData("a-$(nothing or 'b')-c", "a-b-c")]
    [InlineData("$(\"x\" .. 'y')", "xy")]
    [InlineData("$(type(nothing))", "nil")]
    [InlineData("$(type(nothing) == 'nil' and 'none' or 'some')", "none")]
    [InlineData("$(not nothing)", "true")]
    [InlineData("$(1 .. 2)", "12")]
    [InlineData("$(string.upper('ab'))", "AB")]
    [InlineData("$((nothing))", "")]
    public void Renders_expressions(string template, string expected) =>
        Assert.Equal(expected, LuaTemplate.Compile(template).Render(new TemplateEnvironment(null!)));

    [Theory]
    [InlineData("$(uri_captures user2)")]
    [InlineData("$(a +)")]
    [InlineData("$('open)")]
    public void Rejects_malformed_expressions(string template) =>
        Assert.Throws<FormatException>(() => LuaTemplate.Compile(template));

    [Fact]
    public void Leaves_unbalanced_dollar_text_alone() =>
        Assert.Equal("$(oops", LuaTemplate.Compile("$(oops").Render(new TemplateEnvironment(null!)));
}
