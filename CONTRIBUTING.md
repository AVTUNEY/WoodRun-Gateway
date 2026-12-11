# Contributing to WoodRun

For a bug report, include the gateway version, storage mode, smallest configuration that reproduces the behavior, and the expected and observed results. Replace credentials with sample values. For a vulnerability, use the private channel in [SECURITY.md](SECURITY.md).

Start changes from `main`. Follow the [engineering rules](CLAUDE.md). Keep each pull request focused on one behavior, update the affected [guides](docs/README.md), and include local test results. Contributions are made under [Apache 2.0](LICENSE).

## Local checks

Install the .NET 10 SDK selected by [global.json](global.json), Bash, and Docker with Linux containers. Docker runs the PostgreSQL integration tests.

Run these commands from the gateway repository root.

```sh
dotnet format WoodRun.slnx --verify-no-changes
dotnet build WoodRun.slnx -c Release -warnaserror
./scripts/check-file-sizes.sh
grep -rnE '//|/\*|#region' --include='*.cs' src tests
dotnet test --solution WoodRun.slnx -c Release -- --ignore-exit-code 8
```

The grep output includes generated SDK files and string literals. The architecture suite parses project source and tests for actual comments.

Document changes to observable behavior in the affected guides. Changes to the request path also need a benchmark from [WoodRun.Benchmarks](tests/WoodRun.Benchmarks).
