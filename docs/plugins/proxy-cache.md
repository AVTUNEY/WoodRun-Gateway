# proxy-cache

<img src="../../assets/plugin-icons/proxy-cache.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

Cache eligible upstream responses in node memory.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: proxy-cache
    config:
      strategy: memory
      cache_ttl: 60
```

With this example eligible responses can be reused for 60 seconds. Repeat the same cacheable GET and inspect `X-Cache-Status` for a miss followed by a hit. The request method, response status and content type must match the configured lists. Each node keeps its own cache.

## Inspect or evict a cached response

Read the `X-Cache-Key` response header for the request you want to inspect. On the Admin API, use `GET /proxy-cache/{cache_key}` to look up the entry or `DELETE /proxy-cache/{cache_key}` to evict it. To target a particular plugin instance, use `GET` or `DELETE` on `/proxy-cache/{plugin_id}/caches/{cache_key}`. `DELETE /proxy-cache` clears entries across the node’s proxy caches.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `response_code` | array of integers | `[200,301,404]` |
| `request_method` | array of strings (`HEAD`, `GET`, `POST`, `PATCH`, `PUT`) | `["GET","HEAD"]` |
| `content_type` | array of strings | `["text/plain","application/json"]` |
| `cache_ttl` | integer | `300` |
| `strategy` | string (`memory`) | — |
| `cache_control` | boolean | `false` |
| `ignore_uri_case` | boolean | `false` |
| `storage_ttl` | integer | — |
| `memory` | record | — |
| `memory.dictionary_name` | string | `"woodrun_db_cache"` |
| `vary_query_params` | array of strings | — |
| `vary_headers` | array of strings | — |
| `response_headers` | record | — |
| `response_headers.age` | boolean | `true` |
| `response_headers.X-Cache-Status` | boolean | `true` |
| `response_headers.X-Cache-Key` | boolean | `true` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/proxy-cache
```
