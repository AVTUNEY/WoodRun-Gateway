using WoodRun.Pdk.Requests;

namespace WoodRun.Pdk.Tests.Requests;

public sealed class SearchParamsTests
{
    [Theory]
    [InlineData("apikey=secret&a=1", "apikey", "a=1")]
    [InlineData("a=b/c&apikey=x&apikey=y", "apikey", "a=b%2Fc")]
    [InlineData("a=x y&b", "b", "a=x+y")]
    [InlineData("flag&a=1", "a", "flag=")]
    [InlineData("a=%E2%9C%93&k=v", "k", "a=%E2%9C%93")]
    [InlineData("a=~!'()", "x", "a=%7E%21%27%28%29")]
    public void Remove_reserializes_the_remaining_pairs_like_the_url_standard(string query, string name, string expected)
    {
        Assert.Equal(expected, SearchParams.Remove(query, name));
    }
}
