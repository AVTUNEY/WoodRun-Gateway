# Throughput, latency and soak results

On 2026-12-10, the WoodRun Release build ran in DB-less mode with ReadyToRun, tiered PGO and Server GC with DATAS. The arm64 Docker VM had 12 CPUs and 7.65 GiB of memory. WoodRun used CPUs 2–3 with a processor count of two, nginx used CPUs 4–5, and wrk used CPUs 6–9.

Each cell is the median of three 20-second runs after a ten-second warm-up. Each run used four wrk threads and 128 connections. Latencies are milliseconds.

| Scenario | Requests/s | p50 | p99 | p99.9 |
|---|---:|---:|---:|---:|
| bare | 56,907 | 2.16 | 5.50 | 26.602 |
| key-auth | 53,793 | 2.32 | 4.27 | 6.119 |
| key-auth-rate-log | 26,109 | 4.30 | 10.43 | 14.857 |

The nine WoodRun runs completed with zero socket errors and zero non-2xx/3xx responses. The combined case used a local rate limit of one million requests per second and a log batch size of 100. The sink received 16,957 HTTP log batches from WoodRun during warm-up and measurement.

The public logs contain the original direct-upstream and WoodRun samples.

| Scenario | Run log |
|---|---|
| bare | [bare-20261210-220450.txt](../tests/load/results/bare-20261210-220450.txt) |
| key-auth | [key-auth-20261210-220826.txt](../tests/load/results/key-auth-20261210-220826.txt) |
| key-auth-rate-log | [key-auth-rate-log-20261210-221200.txt](../tests/load/results/key-auth-rate-log-20261210-221200.txt) |

## One-hour reload and upstream-failure soak

Eight persistent clients ran for 3,600.003 seconds. Every one of the 720 changed configurations returned 201 and served its new revision-specific route. The second upstream recovered from 60 outages. The stable route remained available throughout. Of 37,200,894 measured requests, 37,186,135 returned the expected successful body and 14,759 returned 5xx on the flapping route while a fault was active. There were zero other response errors or transport errors.

| Gateway process measurement | Median at 20–30 min | Median at 50–60 min | Peak over the whole hour |
|---|---:|---:|---:|
| RSS, KiB | 136,628 | 138,164 | 138,544 |
| Open file descriptors | 258 | 258 | 259 |

RSS increased by 1,536 KiB (1.1%) across the steady-state windows, within the 5% allowance. Descriptor medians were equal. The harness sampled the gateway process 240 times. [Samples](../tests/load/results/soak-20261210-221536.csv) · [Counters and thresholds](../tests/load/results/soak-20261210-221536.json)


[Run the benchmarks and soak](../tests/load/README.md).
