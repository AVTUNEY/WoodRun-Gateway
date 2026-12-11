namespace WoodRun.Router.Atc.Parsing;

internal sealed class PegState(string input)
{
    private readonly List<AtcRule> _positiveAttempts = [];
    private readonly List<AtcRule> _negativeAttempts = [];
    private List<ParseNode> _siblings = [];
    private Atomicity _atomicity = Atomicity.NonAtomic;
    private bool _negativeLookahead;

    public string Input { get; } = input;

    public int Position { get; private set; }

    public int AttemptPosition { get; private set; }

    public IReadOnlyList<ParseNode> Roots => _siblings;

    public IReadOnlyList<AtcRule> PositiveAttempts => _positiveAttempts;

    public IReadOnlyList<AtcRule> NegativeAttempts => _negativeAttempts;

    public bool Rule(AtcRule rule, Func<bool> body)
    {
        var start = Position;
        var atAttempt = start == AttemptPosition;
        var positiveIndex = atAttempt ? _positiveAttempts.Count : 0;
        var negativeIndex = atAttempt ? _negativeAttempts.Count : 0;
        var previousAttempts = AttemptsAt(start);
        var parentSiblings = _siblings;
        var node = new ParseNode(rule, start);
        _siblings = node.Children;
        var matched = body();
        _siblings = parentSiblings;
        if (matched == _negativeLookahead)
        {
            Track(rule, start, positiveIndex, negativeIndex, previousAttempts);
        }

        if (!matched)
        {
            return false;
        }

        node.End = Position;
        if (_atomicity != Atomicity.Atomic)
        {
            parentSiblings.Add(node);
        }

        return true;
    }

    public bool Atomic(Atomicity atomicity, Func<bool> body)
    {
        var outer = _atomicity;
        _atomicity = atomicity;
        var matched = body();
        _atomicity = outer;
        return matched;
    }

    public bool Sequence(Func<bool> body)
    {
        var start = Position;
        var siblingCount = _siblings.Count;
        if (body())
        {
            return true;
        }

        Restore(start, siblingCount);
        return false;
    }

    public static bool Optional(Func<bool> body)
    {
        body();
        return true;
    }

    public static bool Repeat(Func<bool> body)
    {
        while (body())
        {
        }

        return true;
    }

    public bool Lookahead(bool positive, Func<bool> body)
    {
        var start = Position;
        var siblingCount = _siblings.Count;
        var outer = _negativeLookahead;
        _negativeLookahead = outer ^ !positive;
        var matched = body();
        _negativeLookahead = outer;
        Restore(start, siblingCount);
        return matched == positive;
    }

    public bool Skip() => _atomicity != Atomicity.NonAtomic || Repeat(Whitespace);

    public bool Literal(string text)
    {
        if (Position + text.Length > Input.Length || string.CompareOrdinal(Input, Position, text, 0, text.Length) != 0)
        {
            return false;
        }

        Position += text.Length;
        return true;
    }

    public bool Char(Func<char, bool> predicate)
    {
        if (Position >= Input.Length || !predicate(Input[Position]))
        {
            return false;
        }

        Position++;
        return true;
    }

    public bool AnyCodePoint()
    {
        if (Position >= Input.Length)
        {
            return false;
        }

        Position += char.IsHighSurrogate(Input[Position]) && Position + 1 < Input.Length && char.IsLowSurrogate(Input[Position + 1]) ? 2 : 1;
        return true;
    }

    public bool EndOfInput() => Position == Input.Length;

    public bool Between(int minimum, int maximum, Func<bool> body)
    {
        return Sequence(() =>
        {
            var count = 0;
            while (count < maximum && body())
            {
                count++;
            }

            return count >= minimum;
        });
    }

    private int AttemptsAt(int position) =>
        position == AttemptPosition ? _positiveAttempts.Count + _negativeAttempts.Count : 0;

    private void Track(AtcRule rule, int position, int positiveIndex, int negativeIndex, int previousAttempts)
    {
        if (_atomicity == Atomicity.Atomic)
        {
            return;
        }

        var currentAttempts = AttemptsAt(position);
        if (currentAttempts > previousAttempts && currentAttempts - previousAttempts == 1)
        {
            return;
        }

        if (position == AttemptPosition)
        {
            Truncate(_positiveAttempts, positiveIndex);
            Truncate(_negativeAttempts, negativeIndex);
        }

        if (position > AttemptPosition)
        {
            _positiveAttempts.Clear();
            _negativeAttempts.Clear();
            AttemptPosition = position;
        }

        if (position == AttemptPosition)
        {
            (_negativeLookahead ? _negativeAttempts : _positiveAttempts).Add(rule);
        }
    }

    private bool Whitespace() => Atomic(Atomicity.Atomic, () => Literal(" ") || Literal("\t") || Literal("\r") || Literal("\n"));

    private void Restore(int position, int siblingCount)
    {
        Position = position;
        _siblings.RemoveRange(siblingCount, _siblings.Count - siblingCount);
    }

    private static void Truncate(List<AtcRule> attempts, int length)
    {
        if (attempts.Count > length)
        {
            attempts.RemoveRange(length, attempts.Count - length);
        }
    }
}
