# Admin API

The Admin API listens on `127.0.0.1:8001`, and on `127.0.0.1:8444` with TLS and HTTP/2. Change both with
`admin_listen`. Use `GET /endpoints` to list the paths served by your node. See [Known limitations](limitations.md) for
compatibility details, including DB-less writes and runtime status fields.

With Postgres (`database = postgres`), use entity endpoints to create, update and delete stored configuration. In DB-less mode
(`database = off`) entities are read-only, and you change the gateway by posting a whole config to `/config`.

## Example

```sh
curl -s localhost:8001/services/orders
```

```json
{
  "id": "580c8aca-d632-5804-b307-a24326e1e2d5",
  "name": "orders",
  "retries": 5,
  "protocol": "http",
  "host": "127.0.0.1",
  "port": 9000,
  "path": null,
  "connect_timeout": 60000,
  "tags": ["team-a"],
  "enabled": true
}
```

The response is trimmed. With Postgres, create and change entities with JSON or form bodies:

```sh
curl -i -X POST localhost:8001/services \
  -H 'Content-Type: application/json' \
  -d '{"name":"billing","url":"http://billing.internal:8080/v1"}'
curl -i -X POST localhost:8001/services/billing/routes -d 'name=billing' -d 'paths[]=/billing'
curl -i -X PATCH localhost:8001/services/billing -H 'Content-Type: application/json' -d '{"retries":3}'
curl -i -X DELETE localhost:8001/services/billing
```

## Entities

| Path | Entity |
|---|---|
| `/services`, `/routes` | Services and routes. See [Routes and matching](routing.md). |
| `/consumers` | Consumers. `?custom_id=` finds one consumer by its custom id. |
| `/plugins` | Plugin instances. `/plugins/enabled` lists the plugins this node has loaded. |
| `/upstreams`, `/upstreams/{upstream}/targets` | Load balancers and their targets. |
| `/certificates`, `/snis`, `/ca_certificates` | TLS material. A certificate can also be addressed by one of its SNI names. |
| `/keys`, `/key-sets`, `/vaults` | Keys for plugins and vault entities for secret references. |
| `/key-auths`, `/basic-auths`, `/hmac-auths`, `/jwts`, `/acls`, `/oauth2` | Credentials, when the plugin is loaded. |

Every collection answers the same way:

| Request | Result |
|---|---|
| `GET /services` | One page of services. |
| `POST /services` | Creates a service: `201` with the entity. |
| `GET /services/{id or name}` | One service, or `404`. |
| `PUT /services/{id or name}` | Creates or replaces: `200` with the entity. |
| `PATCH /services/{id or name}` | Changes the fields sent: `200` with the entity. |
| `DELETE /services/{id or name}` | `204`, also when the service does not exist. |
| `GET`, `POST /services/{service}/routes` | Routes of one service, or a new route attached to it. |
| `GET /routes/{route}/service` | The service a route points to. |

Credentials are nested under their consumer the same way, for example `/consumers/alice/key-auth`.

Request bodies can be JSON, `application/x-www-form-urlencoded` or `multipart/form-data`. Arrays in forms use
`name[]=value`. A `POST`, `PUT` or `PATCH` with another content type gets `415`.

### Pages and tags

With Postgres, use `GET /tags` to list tag associations across entity types and `GET /tags/{tag}` for one tag. These two paths return `404` in DB-less mode. In either mode, filter an entity collection such as `/services?tags=team-a` to retrieve matching entities of that type.

```sh
curl -s 'localhost:8001/services?size=1'
curl -s 'localhost:8001/services?tags=team-a,team-b'
curl -s 'localhost:8001/services?tags=team-a/team-b'
```

```json
{
  "data": [{"id": "580c8aca-d632-5804-b307-a24326e1e2d5", "name": "orders"}],
  "offset": "SXxzZXJ2aWNlc3ww...",
  "next": "/services?offset=SXxzZXJ2aWNlc3ww...&size=1"
}
```

| Parameter | Default | Description |
|---|---|---|
| `size` | `100` | Page size, an integer from 1 to 1000. |
| `offset` | none | The `offset` value from the previous page. |
| `tags` | none | `a,b` matches entities with all the tags, `a/b` entities with any of them. At most 5 tags. |

The last page has `"next": null` and no `offset`.

### Upstream health

| Request | Result |
|---|---|
| `GET /upstreams/{upstream}/health` | Health of each target, as seen by this node. |
| `GET /upstreams/{upstream}/targets/all` | Every stored target row of the upstream. `/targets` shows only the latest row per target, newest first. |
| `PUT /upstreams/{upstream}/targets/{target}/healthy` | Marks a target healthy: `204`. `unhealthy` does the opposite. |
| `PUT /upstreams/{upstream}/targets/{target}/{address}/healthy` | The same for one resolved address of a target. |

### Node and schemas

| Request | Result |
|---|---|
| `GET /` | Version, node id, loaded plugins with their priorities, and the active settings. |
| `GET /endpoints` | Every path this node serves. |
| `GET /schemas/{entity}` | The schema of an entity, such as `services`. |
| `POST /schemas/{entity}/validate` | Checks a body without saving it. |
| `GET /schemas/plugins/{name}` | The schema of a plugin. |
| `POST /schemas/plugins/validate` | Checks a plugin instance without saving it. |
| `GET /clustering/data-planes`, `/clustering/status` | Connected data planes. Only on a control plane, `400` elsewhere. See [Hybrid mode](operations/hybrid-mode.md). |

```sh
curl -s -X POST localhost:8001/schemas/plugins/validate \
  -H 'Content-Type: application/json' \
  -d '{"name":"key-auth","config":{"key_names":["apikey"]}}'
```

```json
{"message":"schema validation successful"}
```

## Configuration

`/config` replaces the whole configuration in DB-less mode. The format is described in
[Declarative config](configuration.md).

```sh
curl -i -X POST localhost:8001/config -F config=@woodrun.yml
curl -i -X POST localhost:8001/config -H 'Content-Type: application/yaml' --data-binary @woodrun.yml
curl -s localhost:8001/config
```

| Request | Result |
|---|---|
| `POST /config` | `201` with the loaded entities, keyed by entity type and id. The new config is live when the response arrives. |
| `POST /config?check_hash=1` | `304` with no body when the config is the one already loaded. |
| `POST /config?flatten_errors=1` | On error, adds a `flattened_errors` list with one item per broken entity. |
| `GET /config` | The current config as YAML text, in a `config` field. |

The config can be a file field or a form field named `config`, a JSON body with a `config` string, a JSON object
with `_format_version` at the top level, or a raw YAML body. An invalid config is rejected and the running one stays:

```json
{
  "code": 14,
  "name": "invalid declarative configuration",
  "message": "declarative config is invalid: {services={{not_a_field=\"unknown field\"}}}",
  "fields": {"services": [{"not_a_field": "unknown field"}]}
}
```

With a database, both `GET` and `POST /config` answer `400`, body
`{"message":"this endpoint is only available when WoodRun is configured to not use a database"}`.

## Status API

The Status API listens on `127.0.0.1:8007`, set by `status_listen`. It is meant for health checks and metrics
scrapers, and serves nothing that changes the gateway.

```sh
curl -s localhost:8007/status
curl -i localhost:8007/status/ready
```

```json
{
  "memory": {
    "lua_shared_dicts": {},
    "workers_lua_vms": [{"http_allocated_gc": "6.35 MiB", "pid": 46391}]
  },
  "server": {
    "connections_active": 1,
    "connections_reading": 0,
    "connections_writing": 1,
    "connections_waiting": 0,
    "connections_accepted": 22,
    "connections_handled": 22,
    "total_requests": 22
  },
  "configuration_hash": "4826ba81c7952497ab52cc1154eb0bfd"
}
```

| Request | Result |
|---|---|
| `GET /status` | Memory and connection counters. Also served on the Admin API. |
| `GET /status?unit=k&scale=0` | Memory in KiB with no decimals. `unit` is `b`, `k`, `m` or `g`, default `m`. `scale` defaults to 2. |
| `GET /status/ready` | `200` with `{"message":"ready"}` when the node is ready, otherwise `503`. Status API only. |
| `GET /metrics` | Prometheus metrics, when the [prometheus](plugins/prometheus.md) plugin is loaded. |

In DB-less mode `/status` reports `configuration_hash`, and `/status/ready` answers `503` with
`{"message":"no configuration available (empty configuration present)"}` until a config is loaded. With Postgres,
`/status` reports `database.reachable` instead, and `/status/ready` answers `503` with
`{"message":"failed to connect to database"}` when the database cannot be reached.

`memory.workers_lua_vms` holds the .NET managed heap of the one WoodRun process. See
[Known limitations](limitations.md).

## Errors

| Status | When | Body |
|---|---|---|
| `400` | Invalid field values | `{"code":2,"name":"schema violation","message":"schema violation (port: value should be between 0 and 65535)","fields":{"port":"value should be between 0 and 65535"}}` |
| `400` | Bad `size` | `{"code":9,"name":"invalid size","message":"size must be an integer between 1 and 1000"}` |
| `400` | Malformed JSON body | `{"message":"Cannot parse JSON body"}` |
| `404` | Unknown path or entity | `{"message":"Not found"}` |
| `405` | Method the path does not support | `{"message":"Method not allowed"}` |
| `405` | Entity write in DB-less mode | `{"code":12,"name":"operation unsupported","message":"cannot create 'services' entities when not using a database"}` |
| `409` | Duplicate unique value | `{"code":5,"name":"unique constraint violation","message":"UNIQUE violation detected on '{name=\"billing\"}'","fields":{"name":"billing"}}` |
| `415` | Body with an unsupported content type | An HTML error page. |
| `500` | Unexpected failure | `{"message":"An unexpected error occurred"}` |

Errors from the data layer always have `code`, `name` and `message`, and `fields` when a field is at fault. Other
errors have only `message`.

Every response carries `Server: woodrun/<version>`, an `X-WoodRun-Admin-Request-ID` and an
`X-WoodRun-Admin-Latency` header in milliseconds. Status API responses carry `X-WoodRun-Status-Request-ID` instead
of the Admin request id. Admin responses also allow cross-origin calls: `Access-Control-Allow-Origin` echoes the
request's `Origin`, or `*` when there is none. `OPTIONS` on a known path answers `204` with the allowed methods
in `Allow`.
