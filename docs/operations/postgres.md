# Postgres

With a database, entities live in Postgres and the [Admin API](../admin-api.md) writes them there. Each node
reads the whole configuration into memory and rebuilds it when the database changes.

## Setup

Build the gateway using [Install and run](../getting-started.md#install). From the WoodRun repository root, start a local Postgres instance for the example.

```sh
docker run -d --name woodrun-db -p 127.0.0.1:5432:5432 \
  -e POSTGRES_USER=woodrun -e POSTGRES_PASSWORD=woodrun -e POSTGRES_DB=woodrun \
  postgres:16-alpine
```

```ini
prefix = ./prefix
database = postgres
pg_host = 127.0.0.1
pg_port = 5432
pg_user = woodrun
pg_password = woodrun
pg_database = woodrun
```

For a shared deployment, use a private database password. Settings can also come from the environment, including `WOODRUN_PG_HOST` and `WOODRUN_PG_PASSWORD`.

Save these settings as `woodrun.conf`. Once Postgres accepts connections, create the tables and start the gateway.

```sh
dotnet out/woodrun.dll migrations bootstrap -c woodrun.conf
dotnet out/woodrun.dll start -c woodrun.conf
```

`start` refuses to run on a database that needs bootstrapping or has new migrations, and prints the command to
run. Connections use the application name `woodrun`.

| Setting | Default | Description |
|---|---|---|
| `pg_host` | `127.0.0.1` | Server host. |
| `pg_port` | `5432` | Server port. |
| `pg_database` | `woodrun` | Database name. |
| `pg_user` | `woodrun` | User name. |
| `pg_password` | none | Password. Can be a `{vault://env/...}` reference. |
| `pg_schema` | none | Schema to use. Without it, the server's current schema, usually `public`. |
| `pg_timeout` | `5000` | Connect and query timeout in milliseconds, rounded up to whole seconds. |
| `pg_ssl` | `off` | Connect over TLS. |
| `pg_ssl_verify` | `off` | With `pg_ssl`, also verify the server certificate and host name. |
| `pg_pool_size` | none | Maximum number of pooled connections. |

`pg_max_concurrent_queries`, `pg_semaphore_timeout`, `pg_keepalive_timeout`, `pg_backlog` and the read-only
`pg_ro_*` settings are accepted and validated, but have no effect yet. All reads go to the `pg_*` server.

## Migrations

```sh
dotnet out/woodrun.dll migrations bootstrap
```

```txt
Bootstrapping database...
migrating core on database 'woodrun'...
core migrated up to: 000_base (executed)
...
session migrated up to: 003_330_to_3100 (executed)
69 migrations processed
69 executed
Database is up-to-date
```

Bootstrap creates the tables for the core and for every plugin in the `plugins` setting. It writes the final
schema in one step and records each migration name.

| Command | What it does |
|---|---|
| `migrations bootstrap` | Create all tables in an empty database. Does nothing if the database is already bootstrapped. |
| `migrations up` | Create the tables of plugins enabled since bootstrap. Steps with a finish part stay pending. |
| `migrations finish` | Complete pending steps. |
| `migrations list` | Print executed, pending and new migrations. |
| `migrations status` | Print the same state as JSON. |
| `migrations reset --yes` (or `-y`) | Drop and recreate the schema, removing all data. |

Options: `-c` / `--conf` for the config file, `-q` / `--quiet` to hide progress messages, `-f` / `--force` on `bootstrap`
to reset first, `--db-timeout` in seconds to replace `pg_timeout`, and `--lock-timeout` in seconds for the
migration lock (default 60).

`migrations list` sets its exit code from the database state:

| Exit code | Meaning |
|---|---|
| `0` | Up to date |
| `3` | Needs bootstrapping |
| `4` | Pending migrations; run `migrations finish` |
| `5` | New migrations available; run `migrations up` |

For example, after adding `key-auth` to `plugins` on a database bootstrapped without it:

```sh
dotnet out/woodrun.dll migrations list
```

```txt
New migrations available:
key-auth: 000_base_key_auth, 002_130_to_140, 003_200_to_210, 004_320_to_330

Run 'woodrun migrations up' to proceed
```

```sh
dotnet out/woodrun.dll migrations up
dotnet out/woodrun.dll migrations finish
```

Only one node runs migrations at a time. A second node gets
`aborted: another node is performing database changes`.

WoodRun refuses to start against a partially migrated schema.

## Clustering

Several WoodRun nodes can share one database. Each node keeps a full copy of the configuration in memory:

- A write through the node's own Admin API rebuilds that node's copy about 50 ms later.
- Each write is also recorded in the `cluster_events` table. Other nodes poll it every `db_update_frequency`
  seconds (default `5`) and rebuild when they see a change.
- `db_update_propagation` (default `0`) adds a delay, in seconds, before other nodes act on a change.
- Entities with a `ttl` expire on time: the node rebuilds when the earliest one is due, and nodes with an Admin
  listener delete expired rows.

`db_cache_ttl`, `db_cache_neg_ttl`, `db_resurrect_ttl` and `db_cache_warmup_entities` have no effect, because
consumers and credentials are loaded with the rest of the configuration instead of on first use.

The rate-limiting `cluster` policy stores its counters in Postgres and needs a database.

To run nodes without a shared database, use [hybrid mode](hybrid-mode.md).
