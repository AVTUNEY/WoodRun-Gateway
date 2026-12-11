namespace WoodRun.Core.Patterns.Translation;

internal static class GroupTranslator
{
    public static void Open(TranslationState state)
    {
        var start = state.Output.Length;
        state.Reader.Next();
        if (state.Reader.Peek() == '*')
        {
            PcreVerb.Translate(state);
            return;
        }
        if (!state.Reader.TryConsume("?"))
        {
            OpenCapture(state, start, null);
            return;
        }
        if (TryNamedCapture(state, start) || TryLookaroundOrAtomic(state, start) || TryPcreExtension(state, start))
        {
            return;
        }
        InlineFlags.Translate(state, start);
    }

    public static void Close(TranslationState state)
    {
        state.Reader.Next();
        if (state.Frames.Count == 0)
        {
            throw TranslationState.Unsupported("unopened group: unbalanced ')'");
        }
        var frame = state.Frames.Pop();
        state.Output.Append(")");
        state.Flags = frame.SavedFlags;
        state.MarkAtom(frame.OutputStart, AtomKind.Atom);
    }

    public static void Push(TranslationState state, int start, string emitted, GroupKind kind)
    {
        state.Frames.Push(new GroupFrame(start, state.Flags, kind));
        state.Output.Append(emitted);
        state.ResetAtom();
    }

    private static void OpenCapture(TranslationState state, int start, string? name)
    {
        if (name is null && state.Flags.NoAutoCapture)
        {
            Push(state, start, "(?:", GroupKind.Plain);
            return;
        }
        state.CaptureCount++;
        if (name is not null)
        {
            GroupNames.Validate(state, name);
            if (!state.Names.TryAdd(name, state.CaptureCount))
            {
                throw TranslationState.Unsupported($"duplicate capture group name '{name}'");
            }
        }
        Push(state, start, "(", GroupKind.Plain);
    }

    private static bool TryNamedCapture(TranslationState state, int start)
    {
        var reader = state.Reader;
        var terminator = reader.TryConsume("P<") ? '>'
            : reader.Peek() == '<' && reader.Peek(1) is not ('=' or '!') && reader.TryConsume("<") ? '>'
            : state.IsPcre && reader.TryConsume("'") ? '\''
            : '\0';
        if (terminator == '\0')
        {
            return false;
        }
        OpenCapture(state, start, reader.ReadUntil(terminator));
        return true;
    }

    private static bool TryLookaroundOrAtomic(TranslationState state, int start)
    {
        string[] openers = ["=", "!", "<=", "<!", ">"];
        var opener = openers.FirstOrDefault(state.Reader.StartsWith);
        if (opener is null)
        {
            return false;
        }
        if (!state.IsPcre)
        {
            throw TranslationState.Unsupported("look-around and atomic groups are not supported");
        }
        state.Reader.Position += opener.Length;
        Push(state, start, "(?" + opener, opener == ">" ? GroupKind.Plain : GroupKind.Lookaround);
        return true;
    }

    private static bool TryPcreExtension(TranslationState state, int start)
    {
        if (!state.IsPcre)
        {
            return false;
        }
        var reader = state.Reader;
        if (reader.TryConsume("#"))
        {
            reader.ReadUntil(')');
            return true;
        }
        if (reader.TryConsume("P="))
        {
            state.EmitAtom($"\\k<{state.ResolveName(reader.ReadUntil(')'))}>");
            return true;
        }
        if (reader.TryConsume("("))
        {
            ConditionalGroup.Open(state, start);
            return true;
        }
        RejectUnsupportedPcreGroup(reader);
        return false;
    }

    private static void RejectUnsupportedPcreGroup(PatternReader reader)
    {
        var next = reader.Peek();
        if (next is '|')
        {
            throw TranslationState.Unsupported("branch reset groups (?|...) are not supported");
        }
        if (next is 'R' or '&' or (>= '0' and <= '9') || reader.StartsWith("P>")
            || (next is '+' or '-' && char.IsAsciiDigit(reader.Peek(1))))
        {
            throw TranslationState.Unsupported("recursion and subroutine calls are not supported");
        }
        if (next == 'C')
        {
            throw TranslationState.Unsupported("callouts are not supported");
        }
    }
}
