using System.Collections.Immutable;

namespace WoodRun.Configuration.Listeners;

internal static class ListenerFlags
{
    public const string Ssl = "ssl";
    public const string Http2 = "http2";
    public const string ProxyProtocol = "proxy_protocol";
    public const string Deferred = "deferred";
    public const string Bind = "bind";
    public const string ReusePort = "reuseport";
    public const string Udp = "udp";
    public const string BacklogPrefix = "backlog=";
    public const string Ipv6OnlyOn = "ipv6only=on";
    public const string Ipv6OnlyOff = "ipv6only=off";
    public const string SoKeepalivePrefix = "so_keepalive=";

    private static readonly ListenerFlag _ssl = Literal(Ssl);
    private static readonly ListenerFlag _proxyProtocol = Literal(ProxyProtocol);
    private static readonly ListenerFlag _bind = Literal(Bind);
    private static readonly ListenerFlag _reusePort = Literal(ReusePort);
    private static readonly ListenerFlag _backlog = new("backlog=%d+", "backlog=[0-9]+");
    private static readonly ListenerFlag _ipv6OnlyOn = Literal(Ipv6OnlyOn);
    private static readonly ListenerFlag _ipv6OnlyOff = Literal(Ipv6OnlyOff);
    private static readonly ListenerFlag _soKeepaliveOn = Literal("so_keepalive=on");
    private static readonly ListenerFlag _soKeepaliveOff = Literal("so_keepalive=off");
    private static readonly ListenerFlag _soKeepaliveCustom = new("so_keepalive=%w*:%w*:%d*", "so_keepalive=[A-Za-z0-9]*:[A-Za-z0-9]*:[0-9]*");

    public static ImmutableArray<ListenerFlag> Http { get; } =
    [
        _ssl, Literal(Http2), _proxyProtocol, Literal(Deferred), _bind, _reusePort, _backlog,
        _ipv6OnlyOn, _ipv6OnlyOff, _soKeepaliveOn, _soKeepaliveOff, _soKeepaliveCustom,
    ];

    public static ImmutableArray<ListenerFlag> Stream { get; } =
    [
        Literal(Udp), _ssl, _proxyProtocol, _bind, _reusePort, _backlog,
        _ipv6OnlyOn, _ipv6OnlyOff, _soKeepaliveOn, _soKeepaliveOff, _soKeepaliveCustom,
    ];

    private static ListenerFlag Literal(string flag) => new(flag, System.Text.RegularExpressions.Regex.Escape(flag));
}
