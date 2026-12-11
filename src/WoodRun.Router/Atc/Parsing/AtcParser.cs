namespace WoodRun.Router.Atc.Parsing;

public static class AtcParser
{
    public static AtcParseResult Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var state = new PegState(source);
        if (!new AtcGrammar(state).Matcher())
        {
            var positives = state.PositiveAttempts.Distinct().Order().ToList();
            var negatives = state.NegativeAttempts.Distinct().Order().ToList();
            return AtcParseResult.Fail(PestErrorText.AtPosition(source, state.AttemptPosition, PestErrorText.ParsingMessage(positives, negatives)));
        }

        var expression = state.Roots[0].First;
        return new AstBuilder(source).Build(expression);
    }
}
