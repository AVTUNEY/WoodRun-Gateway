# key-auth

<img src="../../assets/plugin-icons/key-auth.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Authentication](README.md#authentication)

key-auth identifies the consumer from an API key. Requests without a valid key are rejected with `401`, unless an
anonymous consumer is configured. Priority 1250, protocols `http`, `https`, `grpc`, `grpcs`.

## Example

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    routes:
      - name: orders
        paths: [/orders]
    plugins:
      - name: key-auth
        config:
          key_names: [apikey]
          hide_credentials: true
consumers:
  - username: alice
    keyauth_credentials:
      - key: alice-secret
```

```sh
example_key=alice-secret
curl -i localhost:8000/orders -H "apikey: $example_key"
curl -i 'localhost:8000/orders?apikey=alice-secret'
```

## Configuration

| Field | Type | Default | Description |
|---|---|---|---|
| `key_names` | array of header names | `[apikey]` | Names the plugin looks for, in headers, query and body. Letters, digits, `_` and `-` only. |
| `hide_credentials` | boolean | `false` | Strip the key from the request before it goes upstream. |
| `anonymous` | string | none | Consumer id or username to use when authentication fails. |
| `key_in_header` | boolean | `true` | Look for the key in request headers. |
| `key_in_query` | boolean | `true` | Look for the key in the query string. |
| `key_in_body` | boolean | `false` | Look in the body: form-urlencoded, JSON or multipart. |
| `run_on_preflight` | boolean | `true` | Authenticate `OPTIONS` preflight requests. When `false`, they pass through. |
| `realm` | string | none | Adds `realm="..."` to the `WWW-Authenticate` header on failure. |

Credentials are `keyauth_credentials` entries on a consumer, with a `key` and optional `tags` and `ttl`.

## Behaviour

| Request | Response |
|---|---|
| No key | `401`, body `{"message":"No API key found in request"}`, `WWW-Authenticate: Key` |
| Unknown key | `401`, body `{"message":"Unauthorized"}` |
| The same key name twice with different values | `401`, body `{"message":"Duplicate API key found"}` |
| Valid key | Proxied with consumer headers added |
| Failure with `anonymous` set | Proxied as the anonymous consumer, with `X-Anonymous-Consumer: true` |

Every error body also has a `request_id` field.

Headers added to the upstream request on success: `X-Consumer-ID`, `X-Consumer-Username`, `X-Consumer-Custom-ID`
(when set) and `X-Credential-Identifier`.

With `hide_credentials: false`, the key reaches the upstream in the same place the client sent it. A key in the
query string stays in the upstream URL.

## Differences

None known. Covered by four conformance cases: anonymous consumers, keys in the body, keys in headers and query,
and hidden credentials.
