using System.Collections.Frozen;
using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration.Merging;

internal sealed record MergeResult(
    ConfigurationTable Values,
    FrozenSet<string> KnownProperties,
    ImmutableArray<string> Warnings);
