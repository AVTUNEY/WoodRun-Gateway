namespace WoodRun.Router.Atc.Parsing;

internal readonly record struct SourceLocation(int Line, int Column)
{
    public static SourceLocation Of(string input, int position)
    {
        var line = 1;
        var column = 1;
        var index = 0;
        while (index < position)
        {
            var character = input[index];
            if (character == '\r' && index + 1 < input.Length && input[index + 1] == '\n')
            {
                index += 2;
                (line, column) = (line + 1, 1);
                continue;
            }

            index += char.IsHighSurrogate(character) && index + 1 < input.Length ? 2 : 1;
            (line, column) = character == '\n' ? (line + 1, 1) : (line, column + 1);
        }

        return new SourceLocation(line, column);
    }
}
