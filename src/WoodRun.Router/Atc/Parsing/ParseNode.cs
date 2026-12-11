namespace WoodRun.Router.Atc.Parsing;

internal sealed class ParseNode(AtcRule rule, int start)
{
    public AtcRule Rule { get; } = rule;

    public int Start { get; } = start;

    public int End { get; set; } = start;

    public List<ParseNode> Children { get; } = [];

    public string Text(string source) => source[Start..End];

    public ParseNode First => Children[0];
}
