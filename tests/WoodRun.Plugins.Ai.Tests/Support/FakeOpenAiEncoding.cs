using System.IO.Compression;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class FakeOpenAiEncoding
{
    public const string Good = """{"choices":[{"finish_reason":"stop","index":0,"messages":{"role":"assistant","content":"Dividing by zero is undefined in mathematics because it leads to results that are contradictory or nonsensical."}}],"created":1702325640,"id":"chatcmpl-8Ugx63a79wKACVkaBbKnR2C2HPcxT","model":"gpt-4-0613","object":"chat.completion","usage":{"completion_tokens":139,"prompt_tokens":130,"total_tokens":269}}""";

    public static async Task ReplyAsync(HttpContext context, RecordedRequest request)
    {
        if (!FakeOpenAiRoutes.IsAuthorized(request))
        {
            context.Response.StatusCode = 401;
            return;
        }

        var (status, body) = request.Headers.GetValueOrDefault("x-test-type") switch
        {
            "200_FAULTY" => (200, """{"your_request":{"was_not":"correct but for some reason i return 200 anyway"}}"""),
            "401" => (401, """{"error":{"message":"bad API key"}}"""),
            "500" => (500, """{"error":{"message":"some failure"}}"""),
            "500_FAULTY" => (500, """{"bad_message":{"bad_error":{"unauthorized":"some failure with weird json"}}}"""),
            _ => (200, Good),
        };
        context.Response.StatusCode = status;
        context.Response.Headers.ContentEncoding = "gzip";
        await context.Response.Body.WriteAsync(Gzip(body), context.RequestAborted);
    }

    public static byte[] Gzip(string text)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(text));
        }

        return output.ToArray();
    }
}
