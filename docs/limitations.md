# Known limitations

WoodRun runs on .NET. The following limits apply to configuration, request handling and plugins.

## Not available

| Feature | In WoodRun |
|---|---|
| `pre-function` and `post-function` plugins | Not available. There is no Lua runtime to run the code. |
| `custom_fields_by_lua` on log plugins | Any entry fails validation with `Lua code is not supported`. |
| External plugin servers (Go, Python, JavaScript) | Not available. `pluginserver_*` settings are ignored with a warning. |
| nginx templates and `nginx_*` settings | Ignored with a warning at startup. So are Lua and nginx settings such as `lua_package_path` and `client_body_buffer_size`. |
| Bundled admin GUI | Not shipped. Use the [Admin API](admin-api.md). |
| Wasm filter chains | Not available yet. `wasm*` settings are ignored with a warning. |
| Anonymous usage reports | Never sent. |
| `/timers`, `/cache`, `/cache/{key}`, `/debug/node/log-level`, `/debug/cluster/log-level/{level}`, `/status/dns` | Answer `404` and are not listed by `/endpoints`. They report nginx and Lua runtime state that WoodRun does not have. |
| `/tags` and `/tags/{tag}` in DB-less mode | Answer `404`. These endpoints require Postgres. |
| OpenTelemetry log export | Sampled spans are exported to `traces_endpoint`. Log export to `logs_endpoint` is unavailable. |
| Unusual key types in `certificates` and `keys` | RSA and EC (P-256, P-384, P-521) PEM keys and RSA or EC JWKs work. Ed25519, Ed448 and DSA keys, `OKP` and `oct` JWKs, DER input, and RSA JWK private keys without CRT parameters are rejected. `ssl_dhparam` and inline keys of other types in `woodrun.conf` are only checked for structure. |
| Ed448 keys in jwt `EdDSA` secrets | Rejected with `invalid key`. Ed25519 public keys work. |
| Some regex features in routes | Rejected when the config is validated: Unicode script and binary properties, characters outside the Basic Multilingual Plane inside `[...]`, class set operations, recursion, `(?\|`, `\K`, `\X`, `(*UTF)` and `(?J)`. |
| Mixing node types in hybrid mode | Both planes must run WoodRun. Nodes exchange configuration over the /v1/outlet WebSocket. |
| Data planes of an older release | The config is sent unchanged, without removing fields an older data plane does not know. Run control and data planes of one release. |
| Upgrading old databases step by step | WoodRun rejects partially migrated schemas. Bootstrap installs the full schema for a new database. Enabling a plugin later installs its schema in one step. |

## Runtime behaviour

### Proxying

| Situation | WoodRun behaviour |
|---|---|
| Upstream response without a `Date` header | `Date` added |
| The same request header on several lines | Joined into one line with `, `; `Cookie` with `; ` |
| Retry after a failure | Bodies are streamed. After a connect failure every request is retried; after the request was sent, only idempotent requests without a body |
| `POST` or `PUT` with no body, for example after a method change | `Content-Length: 0` |
| SRV targets of an upstream | Resolved when the balancer refreshes, on TTL expiry |
| Route match cache | Protocol is part of the key |
| `.` in a route regex, on an emoji | Matches half of it, because .NET regexes work on UTF-16 |
| `not in` written as `notin`, or with extra spaces or a tab, in an expression route | Rejected with `unsupported binary operator: <text>` |

### Configuration and validation

- A text value for a numeric
  setting gives `<key> is not a number: '<value>'`. A bad `admin_gui_url` gives `admin_gui_url is invalid: <url>`.
  `[section]` lines in `woodrun.conf` are ignored. In declarative files, a top-level list gives `expected an
  object`, duplicate YAML keys are a parse error, and `.nan` and `.inf` stay strings. An IPv6 host like `[::1]:`
  gives `invalid ipv6 address`.
- A non-empty JSON array given for a record field fails with `expected a record`.
- YAML errors use the format `line:column: problem`. Regex, JSON and TLS diagnostics can include messages from the underlying .NET libraries.
- Deprecated values such as `path_handling = v1` do not log a deprecation warning.
- The configuration hash of a config posted as JSON fields, rather than as `config` text, is computed in a fixed
  order.
- `GET /config` writes fields in schema order and rows sorted by id.

### Admin and Status API

- In DB-less mode, entity writes answer `405 operation unsupported` without validating the body first. Deleting a missing entity returns HTTP 204. Deleting an existing entity returns HTTP 405.
- `GET /` and `GET /status` report runtime facts of a .NET process: `lua_version` holds the .NET runtime
  description, `lua_shared_dicts` is empty, there is one worker pid, and timers are always 0.
- In upstream health reports, `dns` is `A` or `AAAA` from the resolved addresses, or `unknown` for a name that did
  not resolve.

### Database and clusters

- WoodRun rebuilds its whole configuration from Postgres about 50 ms after a local write, after a change event from
  another node (checked every `db_update_frequency`), and when the earliest `ttl` expires.
- Vault references in entities are resolved once, when the configuration is built. Secrets never appear in Admin
  API responses.
- The `vault get` command connects to the database only when the reference names a vault entity prefix.
- A data plane keeps its last config in `woodrun-cluster-config.json.gz` in the prefix, and serves it after a
  restart when the control plane is down.

### Plugins

| Plugin | Behaviour |
|---|---|
| request-transformer | `$(...)` templates accept a subset of Lua: `headers`, `query_params`, `uri_captures`, `shared`, indexing, string and number literals, `nil`, `true`, `false`, `and`, `or`, `not`, `==`, `~=`, `..`, and the functions `type`, `tostring`, `tonumber`, `string.lower`, `string.upper` and `string.len`. Anything else is a config error. |
| hmac-auth, standard-webhooks | Bodies of any size are verified. |
| ldap-auth | At most 30 idle connections. Up to 100,000 cached credentials, cleared on every new config. `verify_ldap_host` uses the system trust store. |
| session | With a database, a session without a consumer is logged out instead of failing with `500`. A null `secret` is random per process. |
| oauth2 | With a database, every bearer request reads its token from Postgres. |
| response-ratelimiting | Headers use the exact usage, storage rounds down to an integer. Redis commands are not pipelined. The `cluster` policy without a database is accepted and fails with `500` at request time. |
| aws-lambda, azure-functions | One total request timeout. The region is not read from instance metadata. Large Azure request bodies are forwarded in full. |
| acme | `woodrun` storage without a database and `shm` storage in hybrid mode are accepted. Only the leaf certificate is served. On a storage cache miss, the default or previous certificate is served while the new one loads. |
| grpc-gateway, grpc-web | `.proto` files load once per config. Server-streaming responses are buffered. A message that does not decode is passed through and logged. Timestamps must be ISO 8601. The `google/api` protos are bundled. |
| prometheus | Connection gauges come from WoodRun's listeners, timers are 0, and `memory_workers_lua_vms_bytes` is the .NET managed heap. There are no shared dict, AI or Wasm metrics. |
| statsd, datadog | Tags are always sent in the order service, route, workspace, consumer, node, status. `shdict_usage` is not sent. The statsd TCP connection is opened per batch. |
| zipkin | A balancer try span lasts the balancer latency, without the connect time of the try. The header and body filter annotations are both taken from the end of the header filter. |
| ai-proxy | Every streamed frame, `data: [DONE]` included, ends with a blank line, so SSE clients see the last event. Anthropic stop reasons are mapped to OpenAI values: `end_turn` to `stop`, `max_tokens` to `length`, `tool_use` to `tool_calls`. |
| ai-proxy with gemini | Service account JSON is checked when the config loads. The token is fetched on the first request and refreshed 60 s before it expires. |
| AI plugins | Upstream and regex errors use .NET texts. Malformed provider data returns a fixed error. ai-response-transformer also drops `Connection` and `Keep-Alive` from upstream headers. |
