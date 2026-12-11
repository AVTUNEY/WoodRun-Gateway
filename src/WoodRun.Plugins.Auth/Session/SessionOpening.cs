namespace WoodRun.Plugins.Auth.Session;

internal sealed record SessionOpening
{
    public required bool Remember { get; init; }

    public required string Cookie { get; init; }

    public required byte[] Header { get; init; }

    public required int Flags { get; init; }

    public required long CreationTime { get; init; }

    public required long RollingOffset { get; init; }

    public required long DataSize { get; init; }

    public required long IdlingOffset { get; init; }

    public string? StorageKey { get; init; }

    public bool NeedsStorage => StorageKey is not null;

    public ReadOnlySpan<byte> Sid => Header.AsSpan(SessionLayout.SidOffset, SessionLayout.SidSize);
}
