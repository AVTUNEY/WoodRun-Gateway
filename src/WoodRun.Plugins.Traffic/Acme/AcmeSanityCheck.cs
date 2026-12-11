using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeSanityCheck
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(60);

    public static async Task<AcmeAdminResult> RunAsync(AcmeRuntime runtime, AcmeConfig config, string host)
    {
        if (!AcmeDomains.Build(config.Domains).Matches(host))
        {
            return Problem(host, "host is not included in plugin config.domains");
        }

        var checkPath = "http://" + host + "/.well-known/acme-challenge/";
        var (reply, error) = await new AcmeHttp(runtime.Http(verify: true), _timeout).SendAsync(HttpMethod.Get, checkPath + "x", null, [], CancellationToken.None);
        if (reply is null)
        {
            return Problem(host, error ?? "");
        }

        if (reply.Body.Contains("no Route matched with those values", StringComparison.Ordinal))
        {
            return Problem(host, checkPath + "* doesn't map to a Route in WoodRun; please refer to docs on how to create dummy Route and Service");
        }

        if (reply.Body != "Not found\n")
        {
            var unexpected = "unexpected response: \"" + reply.Body + "\"";
            return Problem(host, reply.Status != StatusCodes.Status404NotFound ? unexpected + ", unexpected status code: " + reply.Status : unexpected);
        }

        return AcmeAdminResult.Message(StatusCodes.Status200OK, "sanity test for host " + host + " passed");
    }

    private static AcmeAdminResult Problem(string host, string detail) =>
        AcmeAdminResult.Message(StatusCodes.Status400BadRequest, "problem found running sanity check for " + host + ": " + detail);
}
