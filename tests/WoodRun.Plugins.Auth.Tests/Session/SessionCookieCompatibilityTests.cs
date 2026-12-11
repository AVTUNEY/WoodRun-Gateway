using System.Buffers.Text;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Plugins.Auth.Session;
using WoodRun.Plugins.Auth.Tests.Session.Support;
using static WoodRun.Plugins.Auth.Tests.Session.Support.SessionReferenceCookies;

namespace WoodRun.Plugins.Auth.Tests.Session;

public sealed class SessionCookieCompatibilityTests
{
    private const long Later = IssuedAt + 5;

    private static readonly byte[] _referenceSid = [.. Enumerable.Repeat((byte)0x11, 16), .. Enumerable.Repeat((byte)0xAB, 16)];

    [Fact]
    public async Task Opens_a_cookie_issued_by_the_reference_implementation()
    {
        var (session, opened) = await OpenAsync(CookieHeader(Load("plain")), Later);

        Assert.True(opened.Ok, opened.Error);
        Assert.Equal(ConsumerId, session.Data.ConsumerId);
        Assert.Equal(CredentialId, session.Data.CredentialId);
        Assert.Null(session.Data.Groups);
        Assert.Equal(Subject, session.Data.Subject);
        Assert.Equal("default", session.Data.Audience);
        Assert.Equal(IssuedAt, session.Meta!.CreationTime);
        Assert.Equal(Base64Url.EncodeToString(_referenceSid), SessionProperties.Value(session, SessionProperty.Id));
        Assert.Equal("895", SessionProperties.Value(session, SessionProperty.Timeout));
    }

    [Fact]
    public async Task Opens_authenticated_groups_from_a_reference_cookie()
    {
        var (session, opened) = await OpenAsync(CookieHeader(Load("groups")), Later);

        Assert.True(opened.Ok, opened.Error);
        Assert.Equal(["agents", "doubleagents"], session.Data.Groups);
    }

    [Fact]
    public void Encodes_the_same_plaintext_as_the_reference_implementation()
    {
        var header = Header(Value(Load("plain")[0]));
        var ciphertext = Base64Url.DecodeFromChars(Value(Load("plain")[0]).AsSpan(110));
        var plaintext = new byte[ciphertext.Length];
        var keys = SessionKeys.FromSecret(Secret);

        Assert.True(keys.TryDecrypt(_referenceSid, remember: false, ciphertext, header.AsSpan(0, 47), header.AsSpan(47, 16), plaintext));
        var data = SessionData.Create("default");
        data.SetData(ConsumerId, CredentialId, null);
        data.Subject = Subject;
        Assert.Equal(Encoding.UTF8.GetString(plaintext), data.Encode());
    }

    [Fact]
    public async Task Opens_a_deflated_reference_cookie_split_into_three_chunks()
    {
        var cookies = Load("chunked");
        var (session, opened) = await OpenAsync(CookieHeader(cookies), Later);

        Assert.Equal(["session", "session2", "session3"], cookies.Select(static cookie => cookie[..cookie.IndexOf('=', StringComparison.Ordinal)]));
        Assert.Equal(0x10, Header(Value(cookies[0]))[1]);
        Assert.True(opened.Ok, opened.Error);
        Assert.Equal(300, session.Data.Groups!.Count);
    }

    [Fact]
    public async Task Restores_a_session_from_the_reference_remember_cookie()
    {
        var remember = Load("remember")[1];
        var (session, opened) = await OpenAsync(Pair(remember), Later, remember: true);

        Assert.True(opened.Ok, opened.Error);
        Assert.Equal(ConsumerId, session.Data.ConsumerId);
        Assert.Equal(IssuedAt, session.RememberMeta!.CreationTime);
        Assert.Equal(Later, session.Meta!.CreationTime);
    }

    [Fact]
    public void Reference_remember_cookie_carries_the_persistent_attributes() =>
        Assert.EndsWith("; Path=/; SameSite=Strict; Secure; HttpOnly; Expires=Thu, 17 Dec 2026 08:00:00 GMT; Max-Age=604800", Load("remember")[1]);

    [Fact]
    public async Task Refuses_a_reference_cookie_signed_with_another_secret()
    {
        var (_, opened) = await OpenAsync(CookieHeader(Load("plain")), Later, secret: "another secret");

        Assert.Equal("invalid session message authentication code", opened.Error);
    }

    [Fact]
    public async Task Refuses_a_reference_cookie_with_a_changed_payload()
    {
        var cookie = Pair(Load("plain")[0]);
        var index = cookie.Length - 10;
        var tampered = string.Concat(cookie[..index], cookie[index] == 'A' ? "B" : "A", cookie[(index + 1)..]);

        var (_, opened) = await OpenAsync(tampered, Later);

        Assert.Equal("unable to decrypt session data", opened.Error);
    }

    [Theory]
    [InlineData(IssuedAt + 901, "session idling timeout exceeded")]
    [InlineData(IssuedAt - 2, null)]
    public async Task Applies_the_idling_timeout_to_a_reference_cookie(long now, string? error)
    {
        var (_, opened) = await OpenAsync(CookieHeader(Load("plain")), now);

        Assert.Equal(error, opened.Error);
    }

    [Fact]
    public async Task Issues_a_cookie_with_the_reference_header_layout()
    {
        var clock = new SessionClock(IssuedAt);
        var session = new SessionState(Settings(Secret), clock);
        session.Data.SetData(ConsumerId, CredentialId, null);
        session.Data.Subject = Subject;
        var context = SessionRequests.Context();

        Assert.Null(new SessionHeaderFilterSteps(null, NullLogger.Instance).Save(session, context));

        var issued = context.Http.Response.Headers.SetCookie.ToString();
        var reference = Load("plain")[0];
        Assert.Equal(reference.Length, issued.Length);
        Assert.Equal(reference[reference.IndexOf(';', StringComparison.Ordinal)..], issued[issued.IndexOf(';', StringComparison.Ordinal)..]);
        Assert.Equal(Header(Value(reference))[35..47], Header(Value(issued))[35..47]);
        Assert.Equal(Header(Value(reference))[..3], Header(Value(issued))[..3]);
    }

    private static byte[] Header(string cookieValue) => Base64Url.DecodeFromChars(cookieValue.AsSpan(0, 110));

    private static SessionSettings Settings(string secret, bool remember = false) => new(new SessionConfig { Secret = secret, Remember = remember });

    private static async Task<(SessionState Session, SessionOpenResult Opened)> OpenAsync(string cookieHeader, long now, string secret = Secret, bool remember = false)
    {
        var session = new SessionState(Settings(secret, remember), new SessionClock(now));
        var opened = await new SessionAccessSteps(null, NullLogger.Instance).OpenAsync(session, SessionRequests.Context(cookie: cookieHeader));
        return (session, opened);
    }
}
