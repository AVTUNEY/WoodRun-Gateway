import argparse
import json
import os
from pathlib import Path
import re
import statistics
import subprocess
import tempfile
import time
from datetime import datetime

ROOT = Path(__file__).resolve().parent
MODES = {"server": (True, 0), "datas": (True, 1), "workstation": (False, 0)}


def docker(*args, check=True):
    return subprocess.run(["docker", *args], capture_output=True, text=True, check=check).stdout.strip()


def remove(container):
    docker("rm", "-f", container, check=False)


def write_config(image, shared, mode):
    scratch = docker("create", image)
    config = shared / "woodrun.runtimeconfig.json"
    try:
        docker("cp", f"{scratch}:/app/woodrun.runtimeconfig.json", str(config))
    finally:
        remove(scratch)
    contents = json.loads(config.read_text())
    server, datas = MODES[mode]
    settings = contents["runtimeOptions"]["configProperties"]
    settings.update({"System.GC.Server": server, "System.GC.DynamicAdaptationMode": datas})
    config.write_text(json.dumps(contents))


def wait_ready(container, network, expected):
    deadline = time.monotonic() + 60
    while time.monotonic() < deadline:
        probe = subprocess.run(["docker", "run", "--rm", "--network", network, "--entrypoint", "wget", "woodrun-wrk",
                                "-q", "-O", "/dev/null", "http://gateway:8000/"], capture_output=True)
        if not probe.returncode:
            logs = docker("logs", container)
            if expected is not None and expected not in logs:
                raise RuntimeError(f"GC settings were not effective: {expected}")
            return expected or "Native AOT, published with server GC and DATAS"
        time.sleep(0.25)
    raise TimeoutError("Gateway failed readiness")


def wrk(network, duration):
    report = docker("run", "--rm", "--network", network, "--cpuset-cpus", "6-9", "-v",
                    f"{ROOT / 'percentiles.lua'}:/percentiles.lua:ro", "woodrun-wrk", "-t4", "-c128",
                    f"-d{duration}s", "--latency", "-s", "/percentiles.lua", "http://gateway:8000/")
    if "Socket errors:" in report or "Non-2xx or 3xx responses:" in report:
        raise RuntimeError(report)
    return report


def metrics(report):
    throughput = float(re.search(r"^Requests/sec:\s*([\d.]+)", report, re.MULTILINE)[1])
    units = {"us": 0.001, "ms": 1, "s": 1000}
    latency = []
    for label in ("50%", "99%", "p99.9"):
        match = re.search(r"^\s*" + re.escape(label) + r"\s+([\d.]+)(us|ms|s)[ \t]*\r?$", report, re.MULTILINE)
        if not match:
            raise ValueError(f"Missing wrk percentile {label}")
        latency.append(float(match[1]) * units[match[2]])
    return throughput, *latency


def measure(image, network, shared, mode):
    settings = []
    marker = None
    if mode != "native-datas":
        write_config(image, shared, mode)
        server, datas = MODES[mode]
        marker = f"load-gc server={server} datas={datas} processors=2"
        settings = ["-e", "DOTNET_STARTUP_HOOKS=/load/GcProbe.dll",
                    "-e", f"DOTNET_gcServer={int(server)}", "-e", f"DOTNET_GCDynamicAdaptationMode={datas}",
                    "-v", f"{shared / 'woodrun.runtimeconfig.json'}:/app/woodrun.runtimeconfig.json:ro",
                    "-v", f"{shared / 'WoodRun.Load.GcProbe.dll'}:/load/GcProbe.dll:ro"]
    container = docker("run", "-d", "--network", network, "--network-alias", "gateway",
                       "--cpuset-cpus", "2-3", "-e", "DOTNET_PROCESSOR_COUNT=2", *settings,
                       "-v", f"{ROOT / 'bare.yml'}:/woodrun.yml:ro", image)
    try:
        marker = wait_ready(container, network, marker)
        wrk(network, 10)
        return marker + "\n" + wrk(network, 20)
    finally:
        remove(container)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--image", required=True)
    parser.add_argument("--native-image", required=True)
    args = parser.parse_args()
    network = f"woodrun-tuning-{os.getpid()}"
    images = {mode: args.image for mode in MODES} | {"native-datas": args.native_image}
    reports = {mode: [] for mode in images}
    output = ROOT / "results" / f"gc-{datetime.now():%Y%m%d-%H%M%S}.txt"
    docker("network", "create", network)
    upstream = f"{network}-upstream"
    try:
        docker("run", "-d", "--name", upstream, "--network", network, "--network-alias", "bench-upstream",
               "--cpuset-cpus", "4-5", "-v", f"{ROOT / 'nginx.conf'}:/etc/nginx/nginx.conf:ro", "nginx:1.27-alpine")
        with tempfile.TemporaryDirectory(prefix="woodrun-tuning-") as directory, output.open("w") as log:
            shared = Path(directory)
            subprocess.run(["dotnet", "build", str(ROOT / "GcProbe"), "-c", "Release", "-o", str(shared)], check=True)
            print(f"Image {docker('image', 'inspect', args.image, '--format', '{{.Id}}')}", file=log)
            print(f"Native image {docker('image', 'inspect', args.native_image, '--format', '{{.Id}}')}", file=log)
            modes = list(images)
            for round_index in range(len(modes)):
                for mode in modes[round_index:] + modes[:round_index]:
                    report = measure(images[mode], network, shared, mode)
                    print(f"\n{mode} round {round_index + 1}\n{report}", file=log, flush=True)
                    reports[mode].append(metrics(report))
    finally:
        remove(upstream)
        docker("network", "rm", network, check=False)
    for mode, values in reports.items():
        rps, p50, p99, p999 = map(statistics.median, zip(*values))
        print(f"{mode} median requests/s {rps:.2f} p50 {p50:.3f} ms p99 {p99:.3f} ms p99.9 {p999:.3f} ms")
    print(output)


if __name__ == "__main__":
    main()
