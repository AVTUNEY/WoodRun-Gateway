using WoodRun.Admin.Status;

namespace WoodRun.Admin.Tests.Status;

public sealed class MemoryUnitsTests
{
    [Theory]
    [InlineData(null, null, 1048576L, "1.00 MiB")]
    [InlineData("k", "0", 2048L, "2 KiB")]
    [InlineData("G", "3", 1073741824L, "1.000 GiB")]
    public void Format_ScalesToUnit(string? unit, string? scale, long bytes, string expected)
    {
        var (units, _) = MemoryUnits.Parse(unit, scale);

        Assert.Equal(expected, units!.Format(bytes).GetValue<string>());
    }

    [Fact]
    public void Format_Bytes_ReturnsNumber()
    {
        var (units, _) = MemoryUnits.Parse("b", null);

        Assert.Equal(512L, units!.Format(512).GetValue<long>());
    }

    [Fact]
    public void Parse_UnknownUnit_ReportsError()
    {
        var (units, error) = MemoryUnits.Parse("x", null);

        Assert.Null(units);
        Assert.Equal("invalid unit 'x' (expected 'k/K', 'm/M', or 'g/G')", error);
    }

    [Fact]
    public void Parse_NegativeScale_ReportsError()
    {
        var (units, error) = MemoryUnits.Parse("m", "-1");

        Assert.Null(units);
        Assert.Equal("scale must be equal or greater than 0", error);
    }
}
