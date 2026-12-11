# Hybrid mode

In hybrid mode, one node is the control plane: it owns the [Postgres](postgres.md) database and the
[Admin API](../admin-api.md). Data planes have no database. They connect to the control plane over mutual TLS,
receive the full configuration, and proxy traffic.

## Example

Build the gateway on both nodes and provision the control plane’s database using the [Postgres guide](postgres.md#setup). For this shared-certificate example, run the following command once.

```sh
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 365 \
  -subj "/CN=woodrun_clustering" -keyout cluster.key -out cluster.crt
```

Place `cluster.crt` and `cluster.key` in `/etc/woodrun/` on each node and restrict access to the private key. Save each configuration on its corresponding node. Replace `cp.internal` with a name that the data plane can resolve and reach.

```ini
prefix = ./control-plane-prefix
role = control_plane
database = postgres
pg_host = 127.0.0.1
pg_password = woodrun
proxy_listen = off
admin_listen = 127.0.0.1:8001
cluster_listen = 0.0.0.0:8005
cluster_cert = /etc/woodrun/cluster.crt
cluster_cert_key = /etc/woodrun/cluster.key
```

```ini
prefix = ./data-plane-prefix
role = data_plane
database = off
proxy_listen = 0.0.0.0:8000
admin_listen = off
cluster_control_plane = cp.internal:8005
cluster_cert = /etc/woodrun/cluster.crt
cluster_cert_key = /etc/woodrun/cluster.key
cluster_dp_labels = deployment:docs,region:local
```

Set the control plane’s `pg_host` and `pg_password` to the values for your Postgres instance. From the repository root on the control-plane node, run the migrations and start the node.

```sh
dotnet out/woodrun.dll migrations bootstrap -c control-plane.conf
dotnet out/woodrun.dll start -c control-plane.conf
```

On the data-plane node, start the proxy from its repository root.

```sh
dotnet out/woodrun.dll start -c data-plane.conf
```

Entities created through the control plane's Admin API reach the data plane within a few seconds.

## Control plane

A control plane needs `database = postgres`, an `admin_listen` and a `cluster_listen`; WoodRun refuses to start
otherwise. It serves data planes on `cluster_listen` (default `0.0.0.0:8005`), TLS only.

It records every data plane in the `clustering_data_planes` table. List them through the Admin API:

```sh
curl -s localhost:8001/clustering/data-planes
```

```json
{
  "data": [
    {
      "id": "f1ae0f7a-13b6-490a-b460-0f4f7317cbe8",
      "ip": "127.0.0.1",
      "config_hash": "82ff81695083031ec6d04edbd284b2ea",
      "version": "0.1.0",
      "sync_status": "normal",
      "labels": {"region": "local", "deployment": "docs"},
      "cert_details": {"expiry_timestamp": 1828462117},
      "ttl": 1209597
    }
  ],
  "next": null
}
```

`GET /clustering/status` returns the same data planes keyed by id, with a `Deprecation: true` header. On a node
that is not a control plane, both routes answer `400`.

A row expires `cluster_data_plane_purge_delay` seconds after the data plane was last seen (default `1209600`,
14 days, minimum `60`).

## Data planes

A data plane needs `database = off` and a `proxy_listen`. It connects to `cluster_control_plane` (default
`127.0.0.1:8005`) and introduces itself with its node id, host name, version, plugins and labels.

The node id is kept in `woodrun.id` in the prefix, so a restarted data plane keeps its row on the control plane.

`cluster_dp_labels` is a comma-separated list of up to 10 `key:value` pairs. Keys and values are 1 to 63
characters. Keys cannot start with `woodrun`, `konnect`, `insomnia`, `mesh` or `kic`. Labels are only allowed on
data planes.

The data plane's [Status API](../admin-api.md) reports what it is serving:

| Request | Response |
|---|---|
| `GET /status` | Includes `configuration_hash` of the running configuration. |
| `GET /status/ready` before any configuration | `503`, `{"message":"no configuration available (empty configuration present)"}` |
| `GET /status/ready` after a configuration | `200`, `{"message":"ready"}` |

The last configuration received is written to `woodrun-cluster-config.json.gz` in the prefix and loaded at start.
A data plane that restarts while the control plane is down keeps serving that configuration.

## Certificates

`cluster_cert` and `cluster_cert_key` are required on both sides. Each takes a file path, PEM text, or
base64-encoded PEM.

| `cluster_mtls` | Check |
|---|---|
| `shared` (default) | Every node uses the same certificate. Each side accepts the peer only if it presents exactly that certificate. Names are not checked. |
| `pki` | Each node has its own certificate, signed by `cluster_ca_cert`. Each side checks the peer's chain against that CA only. The data plane also checks that the control plane's certificate matches `cluster_server_name`, or the host in `cluster_control_plane` when that is not set. |

With `pki`, set `cluster_ca_cert` on both sides; the control plane refuses to start without it. Revocation is not
checked.

## Sync

The control plane exports the configuration from its database, leaving out disabled services, routes and plugins.
It pushes a new export:

- when it starts,
- after every change to the database, whether written through its own Admin API or by another node,
- at most once every `db_update_frequency` seconds (default `5`).

A data plane that connects gets the current export at once. It applies a configuration only when its hash
differs from the one it is running.

The data plane sends a ping with its hash right after it applies a configuration and every 30 seconds. The
control plane stores the hash in `config_hash`. Either side drops the connection after 45 seconds without a
message, and the data plane reconnects after a random 5 to 10 seconds.

Compatibility is checked on every connection and push:

| `sync_status` | Cause | Result |
|---|---|---|
| `normal` | Compatible | Configuration is sent. |
| `woodrun_version_incompatible` | Different major version, or a data plane with a newer minor version | Connection closed. |
| `plugin_set_incompatible` | A configured plugin is missing on the data plane | Configuration not sent. |
| `plugin_version_incompatible` | A configured plugin has an incompatible version | Configuration not sent. |

`cluster_max_payload` (default `16777216`, minimum `4194304`) limits the size of a message in bytes. A
larger message closes the connection.

## Differences

- Hybrid mode requires WoodRun on both the control plane and the data plane.
- Fields are not removed for data planes of an older minor version; the configuration is sent unchanged.
- `cluster_rpc`, `cluster_rpc_sync`, incremental sync, `cluster_use_proxy` and `cluster_ocsp` are not implemented.
  The settings are validated but have no effect.

See [known limitations](../limitations.md) for the full list.
