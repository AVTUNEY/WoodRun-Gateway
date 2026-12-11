# Node settings and CLI

Use `woodrun.conf` for settings that belong to **one gateway process**, such as ports, database credentials and the runtime directory. Use the [declarative configuration](../configuration.md) for services, routes, credentials and plugins that the gateway serves.

## Start a local node

After [building WoodRun and saving the example woodrun.yml](../getting-started.md), save the following as `woodrun.conf` in the repository root.

```ini
prefix = ./prefix
database = off
declarative_config = ./woodrun.yml
proxy_listen = 127.0.0.1:8000
admin_listen = 127.0.0.1:8001
status_listen = 127.0.0.1:8007
```

```sh
dotnet out/woodrun.dll check woodrun.conf
dotnet out/woodrun.dll config parse woodrun.yml -c woodrun.conf
dotnet out/woodrun.dll start -c woodrun.conf
```

The first command checks the node settings. The second validates the entities with this node’s plugin list and router settings. The third runs in the foreground. In another terminal, request `curl -i http://127.0.0.1:8007/status/ready` to check readiness.

## Override a setting

Process environment variables override the file, and the file overrides built-in defaults. For example, `WOODRUN_PROXY_LISTEN=127.0.0.1:8100` changes the example’s proxy port. Pass `-c woodrun.conf` when you keep a file in the working directory. Without an explicit path, the loader searches `/etc/woodrun/woodrun.conf` and then `/etc/woodrun.conf`.

| Setting | Built-in behavior |
|---|---|
| `prefix` | Defaults to `/usr/local/woodrun/`. Choose a writable directory for node identity, generated certificate files and other runtime state. |
| `database` | Defaults to `postgres`. Use `off` for a file-backed node. See [Postgres](postgres.md). |
| `role` | Defaults to `traditional`. A control plane distributes configuration to data planes in [hybrid mode](hybrid-mode.md). |
| `proxy_listen` | HTTP on port 8000 and HTTPS with HTTP/2 on 8443, on all IPv4 interfaces. |
| `admin_listen` | HTTP on 8001 and HTTPS with HTTP/2 on 8444, both on IPv4 loopback. |
| `status_listen` | HTTP on IPv4 loopback port 8007 for [readiness and metrics](monitoring.md). |
| `stream_listen` | Off by default. Configure separate [stream listeners](../stream.md) for TCP, TLS or UDP. |
| `plugins` | Defaults to `bundled`. This controls which plugin types the node loads. [Plugin instances](../plugin-scopes.md) control where they run. |

## CLI commands

Run `dotnet out/woodrun.dll` without arguments to list the commands in your build.

| Command | Use |
|---|---|
| `version`, `version -a` | Print the WoodRun version. The longer form also prints the .NET runtime version. |
| `check <node.conf>` | Validate the node settings file. |
| `config parse <entities.yml> -c <node.conf>` | Validate a declarative file without applying it. |
| `start -c <node.conf>` | Load the configuration and run the node until shutdown. |
| `vault get <reference> -c <node.conf>` | Resolve and print one value. See [Secret references](vaults.md). |
| `migrations <subcommand> -c <node.conf>` | Bootstrap, inspect or update a Postgres schema. See [Migrations](postgres.md#migrations). |

Restart the process after changing listener or node settings. For changes to entities on a running DB-less node, [post the declarative file to the Admin API](../configuration.md#loading-a-new-config).
