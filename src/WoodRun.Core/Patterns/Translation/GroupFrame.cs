namespace WoodRun.Core.Patterns.Translation;

internal readonly record struct GroupFrame(int OutputStart, FlagState SavedFlags, GroupKind Kind);
