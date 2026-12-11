# WoodRun engineering rules

Use WoodRun in product names and messages, `woodrun` for the executable, `WOODRUN_` for environment variables, and `X-WoodRun-` for product headers. Preserve original licenses and notices.

Use modern C#, file-scoped namespaces, `var`, and one top-level type per file. Keep source and test files within 500 lines, methods within 40 lines, documentation within 300 lines, and test YAML within 150 lines. Keep source, tests, scripts, and project files free of comments. Put explanations in documentation.

Keep the request path allocation-conscious. Avoid LINQ, boxing, dynamic dispatch via reflection, blocking waits, capturing lambdas, per-request string formatting, and locks. Build immutable lookup tables during config loading. Preserve cancellation, use pooled buffers with deterministic cleanup, and use source-generated serializers.

Run the checks in [CONTRIBUTING.md](CONTRIBUTING.md) locally before every commit. Measure request-path changes using the benchmarks. Document changes in observable behaviour and cover them with regression tests. Record an architectural decision before introducing a dependency.

Keep commits small, use the configured Git identity, and keep personal information out of public files and release artifacts.
