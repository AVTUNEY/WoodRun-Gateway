using WoodRun.Schema.Errors;

namespace WoodRun.Admin.Tests.Errors;

public sealed class LuaPrettyTextTests
{
    [Fact]
    public void Write_SortsKeysAndQuotesStrings() =>
        Assert.Equal("""{id="x",name="y"}""", LuaPrettyText.Write(new JsonObject { ["name"] = "y", ["id"] = "x" }));

    [Fact]
    public void Write_BracketsKeywordsAndNonIdentifiers() =>
        Assert.Equal(
            """{["a-b"]=1,["end"]=true}""",
            LuaPrettyText.Write(new JsonObject { ["end"] = true, ["a-b"] = 1 }));

    [Fact]
    public void Write_NestsTables() =>
        Assert.Equal("""{service={name="x"}}""", LuaPrettyText.Write(new JsonObject { ["service"] = new JsonObject { ["name"] = "x" } }));

    [Fact]
    public void Quote_EscapesControlCharacters() => Assert.Equal("\"a\\\"b\\n\\1\"", LuaPrettyText.Quote("a\"b\n\u0001"));
}
