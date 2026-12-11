namespace WoodRun.Core.Protobuf;

internal readonly record struct ProtoToken(ProtoTokenKind Kind, string Text, int Line)
{
    public bool IsSymbol(char symbol) => Kind == ProtoTokenKind.Symbol && Text.Length == 1 && Text[0] == symbol;

    public bool IsWord(string word) => Kind == ProtoTokenKind.Identifier && Text == word;
}
