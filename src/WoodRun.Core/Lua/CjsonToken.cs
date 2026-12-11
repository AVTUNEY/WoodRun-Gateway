namespace WoodRun.Core.Lua;

internal readonly record struct CjsonToken(CjsonTokenType Type, int Index, string? Text = null, double Number = 0, bool Boolean = false)
{
    private static readonly string[] _names =
    [
        "T_OBJ_BEGIN", "T_OBJ_END", "T_ARR_BEGIN", "T_ARR_END", "T_STRING", "T_NUMBER", "T_BOOLEAN", "T_NULL",
        "T_COLON", "T_COMMA", "T_END", "T_WHITESPACE", "T_ERROR", "T_UNKNOWN",
    ];

    public string Found => Type == CjsonTokenType.Error ? Text! : _names[(int)Type];

    public static CjsonToken Failure(int index, string reason) => new(CjsonTokenType.Error, index, reason);
}
