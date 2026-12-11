using WoodRun.Plugins.Observability.Statsd;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdLoggerTests
{
    private static readonly KeyValuePair<string, string>[] _tags = [new("service", "s"), new("status", "200")];

    [Theory]
    [InlineData(null, "woodrun.request.count:1|c|@0.25")]
    [InlineData("dogstatsd", "woodrun.request.count:1|c|@0.25|#service:s,status:200")]
    [InlineData("influxdb", "woodrun.request.count,service=s,status=200:1|c|@0.25")]
    [InlineData("librato", "woodrun.request.count#service=s,status=200:1|c|@0.25")]
    [InlineData("signalfx", "woodrun.request.count[service=s,status=200]:1|c|@0.25")]
    public void Formats_tag_styles(string? style, string expected) =>
        Assert.Equal(expected, StatsdMessage.Create("woodrun", "request.count", "1", "c", 0.25, _tags, style));

    [Fact]
    public void Leaves_out_tags_when_there_are_none() =>
        Assert.Equal("woodrun.request.count:1|c", StatsdMessage.Create("woodrun", "request.count", "1", "c", 1, null, "dogstatsd"));

    [Fact]
    public void Sends_every_message_without_buffering()
    {
        var logger = new StatsdLogger("p", 0, false, static _ => { });

        logger.Send("a", "1", "c", 1);
        logger.Send("b", "2", "ms", null);
        logger.Close();

        Assert.Equal(["p.a:1|c", "p.b:2|ms"], logger.Sent);
    }

    [Fact]
    public void Buffers_messages_up_to_the_packet_size()
    {
        var logger = new StatsdLogger("p", 15, false, static _ => { });

        logger.Send("a", "1", "c", 1);
        logger.Send("b", "2", "c", 1);
        logger.Send("c", "3", "c", 1);
        logger.Close();

        Assert.Equal(["p.a:1|c\np.b:2|c", "p.c:3|c"], logger.Sent);
    }

    [Fact]
    public void Warns_and_defers_a_message_larger_than_the_packet_size()
    {
        var warnings = new List<int>();
        var logger = new StatsdLogger("p", 1, false, warnings.Add);

        logger.Send("a", "1", "c", 1);
        logger.Send("b", "2", "c", 1);
        logger.Close();

        Assert.Equal(["p.a:1|c", "p.b:2|c"], logger.Sent);
        Assert.Equal([7], warnings);
    }

    [Fact]
    public void Does_not_buffer_over_tcp()
    {
        var logger = new StatsdLogger("p", 100, true, static _ => { });

        logger.Send("a", "1", "c", 1);
        logger.Close();

        Assert.Equal(["p.a:1|c"], logger.Sent);
    }
}
