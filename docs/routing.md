# Routes and matching

A route decides which requests go to a service. WoodRun compiles each route to an expression and tries the routes in priority order. The first route that matches wins. When none
matches, the client gets `404` with the message `no Route matched with those values` and a `request_id`.

Inside a route, every field that is set must match. Inside a field, one value is enough.

## Example

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    routes:
      - name: orders
        paths: [/orders]
      - name: archive
        paths: [/orders/archive]
      - name: order-by-id
        paths: ['~/orders/(?<id>\d+)$']
      - name: v2
        paths: [/orders]
        headers:
          x-version: ['2', '~*v2\.\d+']
      - name: writes
        paths: [/orders]
        methods: [POST, PUT]
```

| Request | Route |
|---|---|
| `GET /orders` | `orders` |
| `GET /ordersx` | `orders` |
| `GET /orders/archive/2024` | `archive` |
| `GET /orders/42` | `order-by-id` |
| `GET /orders` with `X-Version: V2.1` | `v2` |
| `POST /orders` | `writes` |
| `POST /orders` with `X-Version: 2` | `v2` |
| `GET /ORDERS` | none, `404` |

An HTTP route must set at least one of `methods`, `hosts`, `headers` or `paths`, or the config fails with
`must set one of 'methods', 'hosts', 'headers', 'paths' when 'protocols' is 'http'`. `protocols` defaults to
`[http, https]`.

This page covers HTTP-family route matching. For configuring the listener or backend protocol, see [TLS, HTTP/2, gRPC and WebSocket](proxy-protocols.md). For address, port and SNI matching on raw connections, see [TCP, TLS and UDP routes](stream.md).

## Paths

A plain path such as `/orders` is a prefix match. It is case-sensitive and does not stop at a `/`, so `/orders`
also matches `/ordersx`. A path that starts with `~` is a regex. WoodRun anchors it at the start of the path.
Named groups such as `(?<id>\d+)` become URI captures that plugins can read.

Before matching, WoodRun drops the query string, decodes percent-encoded characters that are not reserved,
resolves `.` and `..` segments and merges repeated slashes. `/orders/%37` and `/orders//7` both match
`order-by-id` above.

Paths must start with `/` or `~/` and must not contain `//`. WoodRun rejects unsupported regex features, including Unicode script classes, `\K` and recursion, when the config loads.

`strip_path` (default `true`) removes the matched part before the request goes upstream. The service path is put
in front:

| Service URL | Route path | `strip_path` | Request | Upstream path |
|---|---|---|---|---|
| `http://backend` | `/orders` | `true` | `/orders/42?x=1` | `/42?x=1` |
| `http://backend` | `/orders` | `true` | `/orders` | `/` |
| `http://backend` | `/keep` | `false` | `/keep/42` | `/keep/42` |
| `http://backend/v1` | `/api` | `true` | `/api/users` | `/v1/users` |
| `http://backend/v1` | `~/items/(?<id>\d+)` | `true` | `/items/7/detail` | `/v1/detail` |

`path_handling` accepts `v0` and `v1`, but the upstream path is always built with the `v0` rules.

## Hosts

| Value | Matches |
|---|---|
| `shop.example.com` | That host only |
| `*.example.com` | `eu.example.com`, not `example.com` |
| `api.example.*` | Any host that starts with `api.example.` |
| `api.example.org:8443` | That host on port `8443` |

A host can have one wildcard, as the leftmost or rightmost label. Otherwise the config fails with
`invalid wildcard: must have at most one wildcard` or `invalid wildcard: must be placed at leftmost or rightmost label`.

Hosts are compared with the `Host` header as the client sent it, so `SHOP.EXAMPLE.COM` does not match
`*.example.com`. A port in the value is compared with the port in the `Host` header, or with the port the request
arrived on when the header has none.

`preserve_host: true` sends the client's `Host` header upstream instead of the service host.

## Methods and headers

`methods` are compared exactly with the request method. Values must be uppercase letters only; `get` fails with
`invalid value: get`.

`headers` maps a header name to a list of values. Values are compared without case. A value that starts with `~*`
is a case-insensitive regex that is not anchored. When a route lists several headers, all of them must match. The
`Host` header cannot be used here: it fails with `cannot contain 'host' header, which must be specified in the
'hosts' attribute`.

Routes for `https` and `grpcs` can also match on `snis`. Stream routes (`tcp`, `tls`, `udp`) match on `sources`,
`destinations` and `snis` instead of the HTTP fields.

When a route allows only `https` and a request comes over plain HTTP, WoodRun answers with
`https_redirect_status_code`. The default `426` returns `Please use HTTPS protocol`. `301`, `302`, `307` and `308`
redirect to the same URL with `https://`.

## Expressions

Set `router_flavor = expressions` in `woodrun.conf` (or `WOODRUN_ROUTER_FLAVOR=expressions`) to write routes as
expressions. The default flavor is `traditional_compatible`. `traditional` is also accepted and is routed the same
way as `traditional_compatible`.

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    routes:
      - name: orders-v2
        expression: http.path ^= "/orders" && http.headers.x_version == "2"
        priority: 200
      - name: orders
        expression: http.path ^= "/orders"
        priority: 100
      - name: shop-item
        expression: lower(http.host) == "shop.example.com" && http.path ~ "^/items/(?P<id>\\d+)$"
```

`GET /orders/1` with `X-Version: 2` goes to `orders-v2`, without the header to `orders`. `strip_path` applies to
the matched `http.path` prefix, so `/orders/1` reaches the upstream as `/1`.

| Field | Type |
|---|---|
| `http.method`, `http.host`, `http.path`, `net.protocol`, `tls.sni` | string |
| `http.headers.<name>` (lowercase, `-` written as `_`) | string |
| `http.queries.<name>` | string |
| `http.path.segments.<n>`, `http.path.segments.<n>_<m>` | string |
| `http.path.segments.len`, `net.src.port`, `net.dst.port` | integer |
| `net.src.ip`, `net.dst.ip` | IP address |

Operators: `==`, `!=`, `~` (regex), `^=` (prefix), `=^` (suffix), `>`, `>=`, `<`, `<=`, `in`, `not in` and
`contains`. `lower(...)` lowercases a value and `any(...)` makes a predicate true when one of several values
matches. Combine predicates with `&&`, `||`, parentheses and `!(...)`.

Two rules affect how these expressions match requests:

- `||` binds tighter than `&&`, so `a || b && c` means `(a || b) && c`. Use parentheses.
- A field with several values, such as a repeated header, matches only when every value matches. Wrap it in
  `any(...)` to accept one.

A route sets either `expression` or the fields above, not both. Routes without `expression` still work in this
flavor. Invalid expressions fail when the config loads:

| Problem | Error |
|---|---|
| Unknown field | `Router Expression failed validation: Unknown LHS field` |
| Wrong value type | `Router Expression failed validation: Type mismatch between the LHS and RHS values of predicate` |
| `expression` with `paths` | `Router Expression failed validation: cannot set 'expression' with 'methods', 'hosts', 'paths', 'headers', 'snis', 'sources' or 'destinations' simultaneously` |
| `http.path.segments.2_1` | `Router Expression failed validation: illformed http.path.segments.* field` |

## Priority

Expression routes are tried by `priority`, highest first. It ranges from `0` to `70368744177663` and defaults to
`0`. Routes with the same priority are ordered by id.

For all other routes, WoodRun computes the priority from the route's fields. The inputs are which of `methods`, `hosts`, `headers`, `paths`, `snis`, `sources` and
`destinations` are set; whether every host is a plain host without a wildcard; the number of headers; whether the
first path is a regex, and its `regex_priority`; and the length of the first plain path.

That arithmetic shifts some values with 32-bit rules, so the order is not simply "more fields first". Behaviour
checked on a running WoodRun:

| Two routes match | Tried first |
|---|---|
| `/orders` and `/orders/archive` | The longer path |
| Two regex paths | The higher `regex_priority`; on a tie, the order is fixed but arbitrary |
| `shop.example.com` and `*.example.com` | The plain host |
| Plain host only, and a wildcard host with a path and methods | The plain host only |
| `paths` with `headers`, and `paths` with `methods` | The route with headers |
| A regex path alone, and a plain path with methods and headers | The regex path |
| Four fields each, one with a plain path and one with a regex path | The plain path |

A route with several paths of different lengths is split into one matcher per path length, so each length gets
its own priority. All regex paths of a route stay in one matcher. When the order of two overlapping routes matters, send test requests, or use the expressions
flavor and set `priority` yourself.
