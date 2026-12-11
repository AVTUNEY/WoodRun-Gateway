namespace WoodRun.Llm.Streaming;

public sealed class JsonArrayIteratorState
{
    public bool Started { get; set; }

    public int Position { get; set; }

    public string Input { get; set; } = "";

    public bool Eof { get; set; }
}
