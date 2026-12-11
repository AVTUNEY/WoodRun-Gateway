using System.Collections.Immutable;

namespace WoodRun.Configuration;

public sealed record CertificatePair(ImmutableArray<string> Certificates, ImmutableArray<string> Keys);
