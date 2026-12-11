import argparse
import csv
import http.client
import json
import os
import statistics
import subprocess
import threading
import time
from collections import Counter
from concurrent.futures import ThreadPoolExecutor
from contextlib import ExitStack
from pathlib import Path


def docker(*args):
    return subprocess.check_output(["docker", *args], text=True).strip()


def run_container(stack, name, network, *args):
    container = docker("run", "-d", "--name", name, "--network", network,
                       "--log-opt", "max-size=5m", *args)
    stack.callback(docker, "rm", "-f", container)
    return container


def host_port(container, port):
    return int(docker("port", container, str(port)).rsplit(":", 1)[1])


def config(revision):
    services = []
    for name in ["steady", "flap"]:
        paths = ["/" + name]
        if name == "steady":
            paths.append(f"/revision-{revision}/")
        services.append({"name": name, "url": "http://" + name + ":80",
                         "retries": 0, "connect_timeout": 500,
                         "routes": [{"name": name, "paths": paths}]})
    return json.dumps({"_format_version": "3.0", "services": services})


def request(port, method, path, body=None):
    connection = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
    try:
        connection.request(method, path, body=body, headers={"Content-Type": "application/json"})
        response = connection.getresponse()
        return response.status, response.read()
    finally:
        connection.close()


def wait_ready(port, path="/", timeout=30):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        try:
            if request(port, "GET", path) == (200, b"ok"):
                return
        except (OSError, http.client.HTTPException):
            pass
        time.sleep(0.1)
    raise TimeoutError(f"Port {port} failed readiness at {path}")


def reload_config(admin, proxy, revision):
    body = json.dumps({"config": config(revision)})
    status, response = request(admin, "POST", "/config", body)
    if status != 201:
        raise RuntimeError(f"Reload {revision} returned {status}: {response!r}")
    status, body = request(proxy, "GET", f"/revision-{revision}/")
    if (status, body) != (200, b"ok"):
        raise RuntimeError(f"Revision {revision} returned {status}: {body!r}")


class FaultWindow:
    def __init__(self):
        self.lock = threading.Lock()
        self.epoch = 0

    def mark(self):
        with self.lock:
            self.epoch += 1

    def read(self):
        with self.lock:
            return self.epoch


def load(port, path, fault, stop):
    counts = Counter()
    connection = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
    try:
        while not stop.is_set():
            before = fault.read()
            try:
                connection.request("GET", path)
                response = connection.getresponse()
                body = response.read()
                after = fault.read()
                if response.status == 200 and body == b"ok":
                    counts["ok"] += 1
                elif 500 <= response.status < 600 and path == "/flap" and (before % 2 or before != after):
                    counts["fault_5xx"] += 1
                else:
                    key = f"unexpected_{path[1:]}_{response.status}"
                    counts[key] += 1
                    if counts[key] == 1:
                        print(f"{time.time():.3f} {key} fault epochs {before}/{after} body {body[:256]!r}", flush=True)
            except (OSError, http.client.HTTPException) as error:
                key = "transport_" + type(error).__name__
                counts[key] += 1
                if counts[key] == 1:
                    print(f"{time.time():.3f} {path} {key} {error}", flush=True)
                connection.close()
    finally:
        connection.close()
    return counts


def resources(gateway):
    sample = docker("exec", gateway, "sh", "-c",
                    "awk '/^VmRSS:/{print $2}' /proc/1/status && ls -1 /proc/1/fd | wc -l")
    return tuple(map(int, sample.split()))


def exercise(seconds, admin, proxy, gateway, upstream, rows, fault):
    start = time.monotonic()
    reload_at = sample_at = 0
    flap_at = 30
    revision = cycles = 0
    while (elapsed := time.monotonic() - start) < seconds:
        if elapsed >= flap_at:
            if fault.read() % 2:
                docker("start", upstream)
                wait_ready(host_port(upstream, 80))
                fault.mark()
                cycles += 1
                flap_at += 55
            else:
                fault.mark()
                docker("stop", "-t", "1", upstream)
                flap_at += 5
        if elapsed >= reload_at:
            revision += 1
            reload_config(admin, proxy, revision)
            reload_at += 5
        if elapsed >= sample_at:
            rss, handles = resources(gateway)
            rows.writerow([round(elapsed, 1), revision, cycles, rss, handles])
            sample_at += 15
        time.sleep(0.05)
    return revision, cycles, round(time.monotonic() - start, 3)


def evaluate(samples, seconds, counts):
    with samples.open() as stream:
        rows = list(csv.DictReader(stream))
    steady = [r for r in rows if float(r["seconds"]) >= seconds / 3]
    width = max(1, len(steady) // 4)
    result = {}
    flat = True
    for name, tolerance in [("rss_kib", 0.05), ("open_fds", 0.02)]:
        early = statistics.median(int(r[name]) for r in steady[:width])
        late = statistics.median(int(r[name]) for r in steady[-width:])
        allowance = max(2 if name == "open_fds" else 0, early * tolerance)
        result[name] = {"early_median": early, "late_median": late,
                        "growth_limit": allowance, "peak": max(int(r[name]) for r in rows)}
        flat &= late <= early + allowance
    return {"resources": result, "passed": flat and counts["ok"] > 0 and counts["fault_5xx"] > 0
            and sum(counts.values()) == counts["ok"] + counts["fault_5xx"]}


def start_gateways(stack, prefix, network, path, image):
    for name in ["steady", "flap"]:
        container = run_container(stack, prefix + "-" + name, network, "--network-alias", name,
                                  "--cpuset-cpus", "4-5", "-p", "127.0.0.1::80",
                                  "-v", f"{path}/nginx.conf:/etc/nginx/nginx.conf:ro", "nginx:1.27-alpine")
        wait_ready(host_port(container, 80))
    upstream = container
    gateway = run_container(stack, prefix + "-gateway", network, "--cpuset-cpus", "2-3",
                            "-e", "DOTNET_PROCESSOR_COUNT=2", "-e", "WOODRUN_DECLARATIVE_CONFIG=",
                            "-e", "WOODRUN_DECLARATIVE_CONFIG_STRING=" + config(0),
                            "-e", "WOODRUN_ADMIN_LISTEN=0.0.0.0:8001", "-p", "127.0.0.1::8000",
                            "-p", "127.0.0.1::8001", image)
    proxy, admin = host_port(gateway, 8000), host_port(gateway, 8001)
    wait_ready(proxy, "/revision-0/")
    return gateway, upstream, proxy, admin


def run(args):
    path = Path(__file__).resolve().parent
    prefix = f"woodrun-soak-{os.getpid()}"
    stamp = time.strftime("%Y%m%d-%H%M%S")
    output = path / "results"
    output.mkdir(exist_ok=True)
    samples = output / f"soak-{stamp}.csv"
    with ExitStack() as stack:
        network = docker("network", "create", prefix)
        stack.callback(docker, "network", "rm", network)
        gateway, upstream, proxy, admin = start_gateways(stack, prefix, network, path, args.image)
        fault, stop = FaultWindow(), threading.Event()
        with samples.open("w", buffering=1) as stream, ThreadPoolExecutor(args.clients) as pool:
            rows = csv.writer(stream)
            rows.writerow(["seconds", "reloads", "recoveries", "rss_kib", "open_fds"])
            futures = [pool.submit(load, proxy, ["/steady", "/flap"][n % 2], fault, stop)
                       for n in range(args.clients)]
            try:
                revisions, cycles, elapsed = exercise(args.seconds, admin, proxy, gateway, upstream, rows, fault)
            finally:
                stop.set()
            counts = sum((future.result() for future in futures), Counter())
        result = {"duration_seconds": elapsed, "clients": args.clients, "image": args.image,
                  "reloads": revisions, "recoveries": cycles, "responses": counts,
                  **evaluate(samples, args.seconds, counts)}
        print(json.dumps(result, indent=2))
        samples.with_suffix(".json").write_text(json.dumps(result, indent=2) + "\n")
        return result["passed"]


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--seconds", type=int, default=3600)
    parser.add_argument("--clients", type=int, default=8)
    parser.add_argument("--image", default="woodrun")
    args = parser.parse_args()
    if args.clients < 2:
        parser.error("at least two clients are needed to exercise both routes")
    if args.seconds < 40:
        parser.error("at least 40 seconds are needed to exercise a full upstream outage")
    raise SystemExit(0 if run(args) else 1)
