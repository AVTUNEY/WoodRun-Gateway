namespace WoodRun.Core.Patterns.Translation;

internal sealed record PreparedPattern(
    string Pattern,
    string? Error,
    IReadOnlyDictionary<string, int> CaptureNames,
    SubjectView View);
