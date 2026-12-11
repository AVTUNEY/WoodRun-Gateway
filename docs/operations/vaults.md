# Secret references

The bundled `env` vault reads values from the gateway process environment. Use a vault reference in supported secret or referenceable fields to keep the value out of declarative files. The Admin API preserves the reference for those entity fields.

## Resolve an environment value

Try the CLI with a disposable example value. `vault get` prints the resolved value to standard output.

```sh
DOCS_LOG_TOKEN=sample-value dotnet out/woodrun.dll vault get '{vault://env/docs-log-token}'
```

The result is `sample-value`. The env backend uppercases the resource name and converts hyphens to underscores. For a JSON object, add a key to the path. For example, with `DOCS_KEYS='{"logging":"sample-value"}'`, the reference `{vault://env/docs-keys/logging}` selects the `logging` property.

## Use the reference in a plugin

Export `DOCS_LOG_TOKEN` in the environment that starts the gateway. This example sends logs to a collector on loopback and supplies a token in the collector request.

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    routes:
      - name: orders
        paths: [/orders]
    plugins:
      - name: http-log
        config:
          http_endpoint: http://127.0.0.1:9900/logs
          headers:
            x-token: "{vault://env/docs-log-token}"
```

Check `GET /plugins` on the Admin API to inspect the stored reference. To verify delivery, send a request through the route and inspect the local collector. Use [http-log](../plugins/http-log.md) for its queue and delivery options.

## Use a named prefix

A vault entity can give a group of environment variables its own prefix. This is a top-level fragment for a declarative file.

```yaml
vaults:
  - name: env
    prefix: billing
    config:
      prefix: BILLING_
```

A reference to `{vault://billing/api-key}` now reads `BILLING_API_KEY` when WoodRun builds the entity snapshot. The built-in `env` name works directly with the CLI. CLI lookups through a named vault entity read that entity from Postgres.

## Node settings and rotation

A node setting can also contain a reference, for example `pg_password = {vault://env/db-password}`. Supply that environment value before starting the process. For a new environment value to take effect, restart the gateway with the updated environment. WoodRun resolves referenceable entity fields when building a snapshot. An unresolved entity reference produces a warning and an empty string. An unresolved reference in the node settings can prevent startup. See [Known limitations](../limitations.md#database-and-clusters) for the timing.
