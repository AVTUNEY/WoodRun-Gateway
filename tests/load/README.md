# WoodRun load and soak tests

`run.sh` measures the direct upstream and WoodRun in sequence on one Docker bridge. It uses the current WoodRun host image. Each target gets a 10-second warm-up and three 20-second wrk samples with four load threads and 128 connections. Run the scenarios on an otherwise idle machine.

| Container | Image | Default CPU set |
|---|---|---|
| Upstream | nginx 1.27 returning `ok` | 4–5 |
| WoodRun | `WOODRUN_IMAGE`, two runtime processors | 2–3 |
| Load generator | `woodrun-wrk` | 6–9 |

Build the framework-dependent JIT image on arm64 with the commands below. Use the matching Linux RID on other architectures.

```sh
docker build -t woodrun-wrk -f tests/load/wrk.Dockerfile tests/load
dotnet publish src/WoodRun.Host -c Release -r linux-arm64 --self-contained false -o tests/load/publish
docker build -t woodrun -f tests/load/woodrun.Dockerfile tests/load
for scenario in bare key-auth key-auth-rate-log; do
  SCENARIO="$scenario" ./tests/load/run.sh || break
done
```

Authenticated requests send a fixed test credential. The combined scenario uses a local per-second rate limit above the upstream ceiling and sends HTTP log batches of up to 100 entries to the upstream. The harness checks for batch deliveries and fails a measurement on wrk socket errors or non-2xx/3xx responses. The result file contains each run's RPS and p50, p90, p99 and p99.9 latency. Compare the median of each metric across runs.

## Soak

`python3 tests/load/soak.py --image woodrun` runs for one hour. It starts two nginx upstreams and a DB-less WoodRun container. Eight persistent HTTP clients split traffic between an always-available route and a route whose upstream stops for five seconds each minute. The Admin client posts a changed declarative configuration every five seconds and checks that the proxy serves the new revision's route.

Only requests to the flapping upstream that overlap a fault window may return 5xx. Recovery ends the window when the upstream answers a direct request. Client transport errors, other statuses and incorrect successful response bodies fail the run. At least one fault response is required.

The CSV under `results/` records the gateway process RSS in KiB and its Linux file descriptor count every 15 seconds. The JSON records request counts and compares the first and last quarters of the samples after warm-up (the first third of the run). The late median RSS may grow by at most 5%. The file descriptor allowance is the larger of two descriptors or 2% of the early median. The raw series and peak values accompany these thresholds.

## Runtime tuning

Build the JIT host and wrk images as above. Publish the native binary with the Linux SDK and its native compiler. On an arm64 host:

```sh
docker run --rm -v "$PWD:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0-noble-aot dotnet publish src/WoodRun.Host -c Release -r linux-arm64 -p:PublishAot=true -p:PublishReadyToRun=false -o tests/load/publish-native
docker build --target native --build-arg PUBLISH_DIR=publish-native -t woodrun-native -f tests/load/woodrun.Dockerfile tests/load
python3 tests/load/tune.py --image woodrun --native-image woodrun-native
```

The tuning harness rotates the order of four configurations over four rounds. Each observation starts a fresh gateway, warms it up for ten seconds and measures twenty seconds with the same pins and connections as the load test. The JIT startup hook reports the effective GC settings. The Native AOT binary uses the host project's server GC and DATAS publish settings. The raw wrk output includes each latency percentile and the two measured image IDs.
