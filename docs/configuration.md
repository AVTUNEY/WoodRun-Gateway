# Declarative config

In DB-less mode, WoodRun reads its whole configuration from one declarative file.

## Example

```yaml
_format_version: "3.0"
_comment: orders platform
services:
  - name: orders
    url: http://orders-backend
    routes:
      - name: orders
        paths: [/orders]
        plugins:
          - name: rate-limiting
            config: {minute: 60, policy: local}
    plugins:
      - name: key-auth
routes:
  - name: orders-admin
    service: orders
    paths: [/admin/orders]
upstreams:
  - name: orders-backend
    targets:
      - target: 10.0.0.11:9000
      - target: 10.0.0.12:9000
        weight: 50
consumers:
  - username: alice
    keyauth_credentials:
      - key: alice-secret
plugins:
  - name: correlation-id
```

```sh
dotnet out/woodrun.dll config parse woodrun.yml
```

```txt
parse successful
```

## Format version

`_format_version` is required. It must be the string `"1.1"`, `"2.1"` or `"3.0"`. Quote it: YAML reads an unquoted
`3.0` as a number, and the file fails with `expected a string`.

Files with `"1.1"` or `"2.1"` are migrated when they load. Route paths that contain only letters, digits, `.`, `-`,
`_`, `~`, `/` and `%` are normalized as plain paths. Any other path gets a `~` prefix and becomes a regex path. After
that the file is treated as `"3.0"`.

Other top-level keys that start with `_`:

| Key | Type | Default | Description |
|---|---|---|---|
| `_transform` | boolean | `true` | Run entity transformations on load, such as hashing basic-auth passwords. Exports set it to `false`. |
| `_comment` | string | none | Free text. Also allowed on every entity. |
| `_ignore` | array | none | Any values, ignored. Also allowed on every entity. |
| `_workspace` | string | `default` | Workspace name. WoodRun has only the `default` workspace. |

The file can be YAML or JSON. A file path must end in `.json`, `.yml` or `.yaml`; any other name fails with
`unknown file type: <path>. (Accepted types: json, yaml)`. Text without a file name is read as JSON first, then
as YAML.

YAML scalars follow YAML 1.1. For example, `yes`, `no`, `on` and `off` are booleans, `0755` is an
octal number, `1:30` is `90` and `1_000` is `1000`. Quote strings that look like these. A tag written as `[on]`
fails with `expected a string`. Duplicate keys in one mapping are a parse error.

## Entities

Each entity type is a top-level list. The core types include `services`, `routes`, `consumers`, `plugins`, `upstreams`,
`targets`, `certificates`, `snis`, `ca_certificates`, `vaults`, `key_sets` and `keys`. Plugins add their own types,
such as `keyauth_credentials`, `basicauth_credentials`, `hmacauth_credentials`, `jwt_secrets`, `acls` and
`oauth2_credentials`.

An entity can also be nested under any entity it references. The nested entity gets the parent's id filled in.
Common nestings:

| Parent | Nested lists |
|---|---|
| `services` | `routes`, `plugins` |
| `routes` | `plugins` |
| `consumers` | `plugins`, credentials such as `keyauth_credentials` and `acls` |
| `upstreams` | `targets` |
| `certificates` | `snis` |
| `key_sets` | `keys` |

A top-level entity refers to another one by name or by id, for example `service: orders` on a route.

Entities without an `id` get one generated from the entity type and its cache key or name.
The same file gives the same ids on every load, so ids in Admin API responses stay stable across reloads.

A plugin must be enabled in the `plugins` setting of `woodrun.conf` (default `bundled`). Otherwise the entry fails
with `plugin '<name>' not enabled; add it to the 'plugins' configuration property`. Plugin pages list their fields,
for example [key-auth](plugins/key-auth.md). Route fields are described in [Routes and matching](routing.md).

### Keys and key sets

Group signing keys by nesting `keys` under a `key_sets` entry. Give each key a `kid` and provide one key representation, either the `jwk` string or the `pem` record. A standalone key can refer to a key set with its `set` field. The Admin API exposes `/keys` and `/key-sets`. For supported key formats, see [Known limitations](limitations.md#not-available).

### Inspect the schema for your build

Read the schema on your own Admin API to find field types, defaults, accepted values and entity checks. For example, `GET /schemas/services` describes upstream connection settings, `GET /schemas/routes` describes match fields, and `GET /schemas/upstreams` includes the balancing and health-check settings. Use `GET /schemas/plugins/{name}` for a specific plugin. `POST /schemas/{entity}/validate` checks an individual entity and `config parse` checks references across the whole declarative file.

To configure an entity for a particular task, see [upstreams and targets](upstreams.md), [certificates and SNIs](proxy-protocols.md), [vaults](operations/vaults.md), or [plugin scope](plugin-scopes.md).

## Validation

`dotnet out/woodrun.dll config parse <file>` checks a file without starting the gateway. It reads `woodrun.conf` with `-c`, so the
`plugins` list and `router_flavor` setting apply. On failure it prints the errors and exits with code 1:

```txt
Error: Failed parsing:
in 'services':
  - in entry 1 of 'services':
    in 'routes':
      - in entry 1 of 'routes':
        in 'paths':
          - in entry 1 of 'paths': should start with: / (fixed path) or ~/ (regex path)
        in 'methods':
          - in entry 1 of 'methods': invalid value: get
```

The Admin API returns the same errors as `400` with code `14`. `fields` follows the shape of the file:

```json
{
  "code": 14,
  "name": "invalid declarative configuration",
  "message": "declarative config is invalid: {services={{routes={{methods={\"invalid value: get\"},paths={\"should start with: / (fixed path) or ~/ (regex path)\"}}}}}}",
  "fields": {
    "services": [{"routes": [{"paths": ["should start with: / (fixed path) or ~/ (regex path)"], "methods": ["invalid value: get"]}]}]
  }
}
```

With `flatten_errors=1`, each failing entity is listed once, with its type, generated id and a dotted field path:

```json
{
  "flattened_errors": [{
    "errors": [
      {"type": "field", "message": "should start with: / (fixed path) or ~/ (regex path)", "field": "paths.1"},
      {"type": "field", "message": "invalid value: get", "field": "methods.1"}
    ],
    "entity_name": "orders",
    "entity_id": "e1c8db17-4cae-5e1a-b314-75bab222b3ca",
    "entity_type": "route"
  }]
}
```

The full response also has `code`, `name`, `message`, `fields`, and the submitted `entity` in each entry. Errors that are keyed by
name rather than by position, such as a duplicate `custom_id` or a reference to a missing service, are left out of
`flattened_errors`.

Other errors you will meet:

| Problem | Error |
|---|---|
| No `_format_version` | `required field missing` |
| Unsupported version | `expected one of: 1.1, 2.1, 3.0` |
| Unknown field | `unknown field` |
| Two entities with the same name | `uniqueness violation: 'services' entity with name set to 'a' already declared` |
| Reference to a missing entity | `invalid reference 'service: does-not-exist' (no such entry in 'services')` |
| YAML syntax | `failed parsing declarative configuration: 4:4: did not find expected '-' indicator` |

## Loading a new config

At startup, WoodRun loads `declarative_config` (a file path) or `declarative_config_string` (the text itself). When
both are set, the string wins. If the file cannot be read or is invalid, the gateway does not start.

```sh
WOODRUN_DATABASE=off WOODRUN_DECLARATIVE_CONFIG=woodrun.yml dotnet out/woodrun.dll start
```

To replace the configuration without a restart, post it to `/config` on the Admin API:

```sh
curl -i localhost:8001/config -F config=@woodrun.yml
curl -i localhost:8001/config --data-binary @woodrun.yml
curl -i 'localhost:8001/config?check_hash=1' -F config=@woodrun.yml
```

| Parameter | Description |
|---|---|
| `config` | The file text, as a form field or a JSON string field. Without it, the raw body is used. A JSON body with `_format_version` is read as the config itself. |
| `check_hash` | With `1`, answer `304` when the text's MD5 hash equals the loaded one. |
| `flatten_errors` | With `1`, `true`, `on` or `yes`, add `flattened_errors` to a `400` response. |

On success the answer is `201` with every loaded entity, keyed by type and id. The new configuration replaces the
old one as a whole, in one swap. On failure the old configuration stays.

`GET /config` returns the loaded configuration as YAML in a `config` field, with `_transform: false`. Keys follow
the schema field order and rows are sorted by id. `GET /status` reports the loaded hash as `configuration_hash`.

With a database, both `/config` routes answer `400` with `this endpoint is only available when WoodRun is configured
to not use a database`. Use the [Admin API](admin-api.md) entity routes instead.
