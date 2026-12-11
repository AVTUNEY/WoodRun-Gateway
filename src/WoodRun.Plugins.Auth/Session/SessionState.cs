namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionState(SessionSettings settings, TimeProvider time)
{
    public SessionSettings Settings { get; } = settings;

    public long Now => time.GetUtcNow().ToUnixTimeSeconds();

    public SessionMeta? Meta { get; set; }

    public SessionMeta? RememberMeta { get; set; }

    public SessionData Data
    {
        get => field ??= SessionData.Create(Settings.Audience);
        set;
    }

    public SessionStatus Status { get; set; } = SessionStatus.New;

    public SessionMeta? MetaFor(bool remember) => remember ? RememberMeta : Meta;

    public bool ShouldRemember => Meta?.HasFlag(SessionLayout.FlagForget) != true && Settings.Remember;
}
