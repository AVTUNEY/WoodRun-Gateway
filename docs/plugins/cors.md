# cors

<img src="../../assets/plugin-icons/cors.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

cors answers browser preflight requests at the gateway and adds `Access-Control-*` headers to proxied responses.
Priority 2000, protocols `http`, `https`, `grpc`, `grpcs`.

## Example

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    routes:
      - name: orders
        paths: [/orders]
    plugins:
      - name: cors
        config:
          origins: ["https://app.example.com"]
          methods: [GET, POST]
          headers: [Authorization, Content-Type]
          max_age: 3600
          credentials: true
```

A preflight request is answered by the gateway and never reaches the upstream:

```sh
curl -i -X OPTIONS localhost:8000/orders \
  -H 'Origin: https://app.example.com' \
  -H 'Access-Control-Request-Method: POST'
```

```http
HTTP/1.1 200 OK
Content-Length: 0
Access-Control-Allow-Credentials: true
Access-Control-Allow-Headers: Authorization,Content-Type
Access-Control-Allow-Methods: GET,POST
Access-Control-Allow-Origin: https://app.example.com
Access-Control-Max-Age: 3600
Vary: Origin
```

## Configuration

| Field | Type | Default | Description |
|---|---|---|---|
| `origins` | array of strings | none | Allowed origins: exact values, regexes, or `*`. Empty allows every origin. |
| `methods` | array | all nine HTTP methods | `Access-Control-Allow-Methods`. |
| `headers` | array | none | `Access-Control-Allow-Headers`. When empty, the request's `Access-Control-Request-Headers` is echoed. |
| `exposed_headers` | array | none | `Access-Control-Expose-Headers`. |
| `max_age` | number | none | `Access-Control-Max-Age`, in seconds. |
| `credentials` | boolean | `false` | Send `Access-Control-Allow-Credentials: true`. |
| `private_network` | boolean | `false` | Send `Access-Control-Allow-Private-Network: true`. |
| `preflight_continue` | boolean | `false` | Proxy preflight requests to the upstream instead of answering them. |
| `allow_origin_absent` | boolean | `true` | Add CORS headers even when the request has no `Origin` header. |

## Origin matching

With one exact origin configured, `Access-Control-Allow-Origin` is that origin on every response, whatever the
request's `Origin` is. The browser compares it with its own origin and blocks the response when they differ.

With several origins or a regex, the request's `Origin` is checked against the list, and the header is only sent
when it matches.

## Differences

None known. Covered by three conformance cases: origin matching, preflight requests and simple requests.
