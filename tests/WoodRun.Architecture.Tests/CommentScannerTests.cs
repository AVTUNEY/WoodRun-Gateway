namespace WoodRun.Architecture.Tests;

public sealed class CommentScannerTests
{
    private const string Slashes = "//";
    private const string BlockOpen = "/*";

    [Theory]
    [InlineData("var url = \"http://example.test\";")]
    [InlineData("var path = @\"C:\\a\"\"//b\";")]
    [InlineData("var text = $\"{(flag ? \"//\" : \"b\")}\";")]
    [InlineData("var raw = \"\"\"\n// inside raw\n\"\"\";")]
    [InlineData("var slash = '/'; var half = total / 2;")]
    [InlineData("var braces = $\"{{literal}} {value}\";")]
    public void FindCommentLines_IgnoresSlashesInsideLiteralsAndOperators(string source)
    {
        Assert.Empty(CommentScanner.FindCommentLines(source));
    }

    [Fact]
    public void FindCommentLines_ReportsLineComments()
    {
        var source = $"var a = 1;\nvar b = 2; {Slashes} note";

        Assert.Equal([2], CommentScanner.FindCommentLines(source));
    }

    [Fact]
    public void FindCommentLines_ReportsBlockAndDocComments()
    {
        var source = $"{BlockOpen} block */\nclass A {{ }}\n{Slashes}/ <summary>";

        Assert.Equal([1, 3], CommentScanner.FindCommentLines(source));
    }

    [Fact]
    public void FindCommentLines_ReportsRegionDirectives()
    {
        var source = "class A\n{\n    #region Fields\n    #endregion\n}";

        Assert.Equal([3, 4], CommentScanner.FindCommentLines(source));
    }
}
