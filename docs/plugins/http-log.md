# http-log

<img src="../../assets/plugin-icons/http-log.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Logging](README.md#logging)

Send serialized gateway log entries to an HTTP collector.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: http-log
    config:
      http_endpoint: http://127.0.0.1:9900/logs
      method: POST
```

Run a collector that accepts JSON at the configured URL. Set `queue.max_batch_size` to control batching. A collector that receives batches larger than one must handle a JSON array. Replace the loopback endpoint with the collector reachable from your gateway.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `http_endpoint` | string | — |
| `method` | string (`POST`, `PUT`, `PATCH`) | `"POST"` |
| `content_type` | string (`application/json`, `application/json; charset=utf-8`) | `"application/json"` |
| `timeout` | number | `10000` |
| `keepalive` | number | `60000` |
| `retry_count` | integer | — |
| `queue_size` | integer | — |
| `flush_timeout` | number | — |
| `headers` | map | — |
| `queue` | record | — |
| `queue.max_batch_size` | integer | `1` |
| `queue.max_coalescing_delay` | number | `1` |
| `queue.max_entries` | integer | `10000` |
| `queue.max_bytes` | integer | — |
| `queue.max_retry_time` | number | `60` |
| `queue.initial_retry_delay` | number | `0.01` |
| `queue.max_retry_delay` | number | `60` |
| `queue.concurrency_limit` | integer (`-1`, `1`) | `1` |
| `custom_fields_by_lua` | map | — |

WoodRun rejects entries in `custom_fields_by_lua`. Leave this map empty.

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/http-log
```
