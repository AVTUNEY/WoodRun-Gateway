using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace WoodRun.Configuration;

public sealed record ConfigurationLoadResult
{
    public WoodRunConfiguration? Configuration { get; private init; }

    public string? Error => Errors.IsEmpty ? null : Errors[0];

    public ImmutableArray<string> Errors { get; private init; } = [];

    [MemberNotNullWhen(true, nameof(Configuration))]
    public bool IsSuccess => Configuration is not null;

    internal static ConfigurationLoadResult Success(WoodRunConfiguration configuration) => new() { Configuration = configuration };

    internal static ConfigurationLoadResult Failure(IEnumerable<string> errors) => new() { Errors = [.. errors] };

    internal static ConfigurationLoadResult Failure(string error) => new() { Errors = [error] };
}
