# TLS, HTTP/2, gRPC and WebSocket

A **listener** determines what clients can connect to. A **route** selects the incoming requests to proxy. The **service URL** determines which protocol WoodRun speaks to the backend. For example, an HTTPS client can reach an HTTP service, or a service can require a client certificate from WoodRun.

## Serve HTTPS locally

Start the [example echo backend](getting-started.md#start-the-example-upstream) and use the getting-started `woodrun.yml`. For this local test, create a short-lived certificate for `localhost`.

```sh
openssl req -x509 -newkey rsa:2048 -nodes -days 1 \
  -subj '/CN=localhost' -addext 'subjectAltName=DNS:localhost' \
  -keyout local.key -out local.crt
```

Add the following settings to the DB-less `woodrun.conf` from [Node settings and CLI](operations/node-settings.md), replacing its `proxy_listen` line. Set the certificate paths to the files you just created.

```ini
proxy_listen = 127.0.0.1:8000, 127.0.0.1:8443 ssl http2
ssl_cert = ./local.crt
ssl_cert_key = ./local.key
```

Start the node and make a request from another terminal. The client uses the local certificate as its trust anchor.

```sh
example_key=alice-secret
curl --cacert local.crt --resolve localhost:8443:127.0.0.1 \
  https://localhost:8443/orders/42 -H "apikey: $example_key"
```

For multiple hostnames, put PEM certificate and private-key contents in a `certificates` entity and nest `snis` entries under it, each with its own `name`. The gateway uses the client’s TLS server name to select a certificate. The listener’s certificate is the fallback. See [ACME](plugins/acme.md) for automatic HTTP-01 issuance.

## Verify the upstream

Set the service URL to `https://` or `grpcs://` and set `tls_verify: true` to verify the backend certificate. For a private CA, add its PEM certificate to the declarative `ca_certificates` collection and put that entity’s ID in the service’s `ca_certificates` list. Use a service hostname that matches the backend certificate.

For upstream mutual TLS, add a separate `certificates` entity containing the gateway’s client certificate and key. Set the service’s `client_certificate` to a reference such as `{id: "<certificate-id>"}`. The backend must trust that client certificate’s issuer.

## Forward a gRPC method

Expose an HTTP/2 listener and configure a native gRPC service. This example assumes a backend on port 50051 implementing `orders.v1.Orders/Get`. The route retains the complete method path.

```yaml
_format_version: "3.0"
services:
  - name: orders-rpc
    url: grpc://127.0.0.1:50051
    routes:
      - name: orders-rpc
        protocols: [grpc, grpcs]
        paths: [/orders.v1.Orders]
        strip_path: false
```

Use a gRPC client with your service definition to call `orders.v1.Orders/Get`. Native gRPC requires HTTP/2 and a gRPC content type. For browser clients, see [grpc-web](plugins/grpc-web.md). To map REST paths and JSON to annotated protobuf methods, see [grpc-gateway](plugins/grpc-gateway.md).

## Forward a WebSocket

Point an HTTP service at a backend that accepts WebSocket upgrades. Match its path with an HTTP or HTTPS route. WoodRun forwards the upgrade and relays messages in both directions. Set `strip_path: false` if the backend expects the same handshake path as the client. The client uses `ws://` for an HTTP listener and `wss://` for HTTPS.

## Run behind another proxy

Set `trusted_ips` in the node configuration to the addresses or CIDRs of your own forwarding proxies. WoodRun accepts the configured `real_ip_header` from a trusted connection. With `real_ip_header = X-Forwarded-For` and `real_ip_recursive = on`, it walks the chain from the right to find the first untrusted address. This affects client-IP rules such as [ip-restriction](plugins/ip-restriction.md).
