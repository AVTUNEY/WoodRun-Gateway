namespace WoodRun.Core.Tests.Patterns;

public sealed record RegexOracleResult(string Subject, bool Matched, IReadOnlyList<string?> Groups);
