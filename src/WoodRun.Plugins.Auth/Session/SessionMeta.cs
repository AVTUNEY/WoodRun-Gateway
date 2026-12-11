namespace WoodRun.Plugins.Auth.Session;

internal sealed record SessionMeta
{
    public required long Timestamp { get; init; }

    public required int Flags { get; init; }

    public required byte[] Sid { get; init; }

    public required long CreationTime { get; init; }

    public required long RollingOffset { get; init; }

    public required long DataSize { get; init; }

    public required long IdlingOffset { get; init; }

    public required byte[] Header { get; init; }

    public string? InitialChunk { get; init; }

    public string? Ciphertext { get; init; }

    public bool HasFlag(int flag) => (Flags & flag) != 0;
}
