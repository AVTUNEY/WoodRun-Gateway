namespace WoodRun.Llm.Filters;

public sealed class AiBodyChunk(ReadOnlyMemory<byte> data, bool isLast)
{
    public ReadOnlyMemory<byte> Data { get; set; } = data;

    public bool IsLast { get; } = isLast;

    public bool EndsResponse { get; set; }
}
