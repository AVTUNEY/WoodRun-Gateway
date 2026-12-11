using System.Buffers;
using System.Text;
using WoodRun.Proxy.Streams.Tls;

namespace WoodRun.Proxy.Tests.Streams;

public sealed class ClientHelloParserTests
{
    [Fact]
    public async Task Reads_the_server_name_of_a_client_hello()
    {
        var hello = await ClientHellos.CaptureAsync("api.example.test");

        var status = ClientHelloParser.TryRead(new ReadOnlySequence<byte>(hello), out var serverName);

        Assert.Equal(ClientHelloStatus.Complete, status);
        Assert.Equal("api.example.test", serverName);
    }

    [Fact]
    public async Task Reads_a_client_hello_split_across_segments()
    {
        var hello = await ClientHellos.CaptureAsync("split.example.test");

        var status = ClientHelloParser.TryRead(ClientHellos.Split(hello, 60), out var serverName);

        Assert.Equal(ClientHelloStatus.Complete, status);
        Assert.Equal("split.example.test", serverName);
    }

    [Fact]
    public async Task A_truncated_client_hello_needs_more_data()
    {
        var hello = await ClientHellos.CaptureAsync("api.example.test");

        Assert.Equal(ClientHelloStatus.Incomplete, ClientHelloParser.TryRead(new ReadOnlySequence<byte>(hello.AsMemory(0, hello.Length - 1)), out _));
        Assert.Equal(ClientHelloStatus.Incomplete, ClientHelloParser.TryRead(new ReadOnlySequence<byte>(hello.AsMemory(0, 3)), out _));
        Assert.Equal(ClientHelloStatus.Incomplete, ClientHelloParser.TryRead(ReadOnlySequence<byte>.Empty, out _));
    }

    [Fact]
    public async Task A_client_hello_without_a_name_has_no_server_name()
    {
        var hello = await ClientHellos.CaptureAsync("127.0.0.1");

        var status = ClientHelloParser.TryRead(new ReadOnlySequence<byte>(hello), out var serverName);

        Assert.Equal(ClientHelloStatus.Complete, status);
        Assert.Null(serverName);
    }

    [Fact]
    public void Plain_text_is_not_tls() =>
        Assert.Equal(ClientHelloStatus.NotTls, ClientHelloParser.TryRead(new ReadOnlySequence<byte>(Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\n")), out _));
}
