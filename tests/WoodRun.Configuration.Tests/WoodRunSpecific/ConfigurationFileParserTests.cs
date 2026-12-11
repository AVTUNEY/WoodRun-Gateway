using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration.Tests.WoodRunSpecific;

public sealed class ConfigurationFileParserTests
{
    [Fact]
    public void Parse_SkipsCommentLinesAndBlankLines()
    {
        var values = ConfigurationFileParser.Parse("# comment\n; another comment\n\n   \nlog_level = debug\n");

        Assert.Equal(["log_level"], values.Keys);
        Assert.Equal("debug", values["log_level"]);
    }

    [Fact]
    public void Parse_JoinsContinuationLines()
    {
        var values = ConfigurationFileParser.Parse("plugins = bundled,\\\n  my-plugin\n");

        Assert.Equal("bundled,  my-plugin", values["plugins"]);
    }

    [Fact]
    public void Parse_NormalizesNumbersLikeLua()
    {
        var values = ConfigurationFileParser.Parse("pg_password = 007\nnginx_main_worker_processes = 0x10\nlmdb_map_size = 1e3\n");

        Assert.Equal("7", values["pg_password"]);
        Assert.Equal("16", values["nginx_main_worker_processes"]);
        Assert.Equal("1000", values["lmdb_map_size"]);
    }

    [Fact]
    public void Parse_TurnsKeysIntoIdentifiers()
    {
        var values = ConfigurationFileParser.Parse("pg-password = secret\n");

        Assert.Equal("secret", values["pg_password"]);
    }

    [Fact]
    public void Parse_IgnoresLinesWithoutAssignment()
    {
        var values = ConfigurationFileParser.Parse("just a value\n[section]\nlog_level = info\n");

        Assert.Equal(["log_level"], values.Keys);
    }

    [Fact]
    public void StripComments_KeepsEscapedOctothorpes()
    {
        Assert.Equal("foo#bar", ConfigurationFileParser.StripComments(@"foo\#bar# this is a comment"));
        Assert.Equal("test#123", ConfigurationFileParser.StripComments(@"test\#123  # do not strip"));
    }
}
