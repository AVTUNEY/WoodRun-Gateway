# Readiness, metrics and request logs

Use the Status API for probes and scrapes. The default address is `127.0.0.1:8007`. A remote collector needs connectivity to the listener configured in `status_listen`.

## Check a node before sending traffic

```sh
curl -i http://127.0.0.1:8007/status/ready
curl -s http://127.0.0.1:8007/status
```

A ready node returns HTTP 200 from `/status/ready`. An empty DB-less configuration can return 503 even though the process is running. On a Postgres node, readiness also checks database connectivity. Inspect the response body to distinguish the causes. For the availability of a particular backend, inspect its [upstream target health](../upstreams.md#failures-and-retries).

## Count requests and measure latency

Add an instance of [prometheus](../plugins/prometheus.md) to a route, service or the whole gateway. This top-level fragment enables status-code counters and latency histograms.

```yaml
plugins:
  - name: prometheus
    config:
      status_code_metrics: true
      latency_metrics: true
```

Send traffic through that route and fetch `curl -s http://127.0.0.1:8007/metrics`. Look for the `woodrun_http_requests_total` counter and `woodrun_request_latency_ms_bucket` histogram series. Compare request latency with upstream latency to distinguish backend time from time spent in the gateway.

## Follow an individual request

Enable [correlation-id](../plugins/correlation-id.md) with `echo_downstream: true` to give a client and its backend the same request identifier. Choose a log destination that your deployment can reach, such as a local file with [file-log](../plugins/file-log.md) or an HTTP collector with [http-log](../plugins/http-log.md).

Use [zipkin](../plugins/zipkin.md) for Zipkin reporting or [opentelemetry](../plugins/opentelemetry.md) to send sampled spans to an OTLP HTTP collector. The response can also carry the trace ID.


## Inspect one request

From loopback, send `X-WoodRun-Request-Debug: *` on a proxy request to collect timing details. Other callers need the active token in `X-WoodRun-Request-Debug-Token`. The node stores it in `<prefix>/.request_debug_token`. Its startup log shows the file path. Keep the token private.

When the gateway exports an outbound HTTP plugin span, its URL replaces query values with `?*` so the collector does not receive those values.
