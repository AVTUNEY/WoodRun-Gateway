# azure-functions

<img src="../../assets/plugin-icons/azure-functions.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Serverless](README.md#serverless)

Forward requests to an HTTP-triggered Azure Function.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: azure-functions
    config:
      appname: example-functions
      functionname: orders
```

Use the Function App name for `appname` and the function’s route segment for `functionname`. The default route prefix is `api`. For functions that require a key, configure `apikey` using your deployment’s secret configuration.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `timeout` | number | `600000` |
| `keepalive` | number | `60000` |
| `https` | boolean | `true` |
| `https_verify` | boolean | `false` |
| `apikey` | string | — |
| `clientid` | string | — |
| `appname` | string | — |
| `hostdomain` | string | `"azurewebsites.net"` |
| `routeprefix` | string | `"api"` |
| `functionname` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/azure-functions
```
