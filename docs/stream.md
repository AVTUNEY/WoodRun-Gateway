# TCP, TLS and UDP routes

Stream routes forward bytes or datagrams. Set `stream_listen` in the node configuration to accept these connections and set `protocols` on each route in the declarative configuration. HTTP paths and methods belong to the [HTTP router](routing.md).

## Forward TCP and UDP locally

For this example run a TCP echo backend on port 9100 and a UDP echo backend on port 9101. Add this line to the [local node settings](operations/node-settings.md#start-a-local-node) and restart WoodRun.

```ini
stream_listen = 127.0.0.1:9200, 127.0.0.1:9201 udp
```

Use this declarative file. Each route matches the local destination port on which its traffic arrives.

```yaml
_format_version: "3.0"
services:
  - name: tcp-echo
    url: tcp://127.0.0.1:9100
    routes:
      - name: tcp-in
        protocols: [tcp]
        destinations: [{port: 9200}]
  - name: udp-echo
    url: udp://127.0.0.1:9101
    read_timeout: 1000
    write_timeout: 1000
    routes:
      - name: udp-in
        protocols: [udp]
        destinations: [{port: 9201}]
```

Connect with `nc 127.0.0.1 9200` for TCP or `nc -u 127.0.0.1 9201` for UDP. Type a line and press Enter. An echo backend returns the same line. A UDP session ends after inactivity, which also determines when its session log is emitted.

## Choose where TLS ends

| Client connection | Listener | Route | Service |
|---|---|---|---|
| Plain TCP | `127.0.0.1:9200` | `protocols: [tcp]` | `tcp://host:port` for plain forwarding, or `tls://host:port` to establish TLS to the backend. |
| TLS terminated by WoodRun | `127.0.0.1:9243 ssl` | `protocols: [tls]`, optionally match `snis` | Use a TCP backend for decrypted bytes or a TLS backend for a second TLS connection. |
| TLS terminated by the backend | `127.0.0.1:9243 ssl` | `protocols: [tls_passthrough]` with the desired `snis` | Use `tcp://host:port` for the backend’s TLS socket. The original encrypted session reaches it. |

For gateway termination, load the certificate for the client’s server name as described in [TLS and HTTP protocols](proxy-protocols.md). A passthrough route can select on the client’s SNI while the backend presents its own certificate.

## Stream plugins

Match on `sources` and `destinations` for address or port restrictions. Use [ip-restriction](plugins/ip-restriction.md) to apply a client IP policy during the connection’s preread phase. For session logging, configure a stream-capable plugin such as [tcp-log](plugins/tcp-log.md) or [http-log](plugins/http-log.md) and explicitly include the stream protocol, for example `protocols: [tcp]`, on the plugin instance.
