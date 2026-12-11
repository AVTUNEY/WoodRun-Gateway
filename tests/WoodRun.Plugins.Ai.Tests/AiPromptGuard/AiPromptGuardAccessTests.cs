using System.Net;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptGuard;

public sealed class AiPromptGuardAccessTests(AiPromptGuardFixture fixture) : IClassFixture<AiPromptGuardFixture>
{
    private const string SystemOnly = """{"messages":[{"role":"system","content":"You run a cheese shop."}]}""";

    [Fact(DisplayName = "ai-prompt-guard: (access) allows message with 'allow' and 'deny' set, with history")]
    public Task Allows_both_with_history() =>
        ExpectAsync("/permit-history", Chat("I think that cheddar is the best cheese.", "No, brie is the best cheese.", "Why brie?"), HttpStatusCode.OK);

    [Fact(DisplayName = "ai-prompt-guard: (access) allows message with 'allow' and 'deny' set, without history")]
    public Task Allows_both_without_history() =>
        ExpectAsync("/block-history", Chat("I think that cheddar is the best cheese.", "No, brie is the best cheese.", "Why brie?"), HttpStatusCode.OK);

    [Fact(DisplayName = "ai-prompt-guard: (access) blocks message with 'allow' and 'deny' set, with history")]
    public Task Blocks_both_with_history() =>
        ExpectAsync("/permit-history", Chat("I think that cheddar or edam are the best cheeses.", "No, brie is the best cheese.", "Why?"), HttpStatusCode.BadRequest);

    [Fact(DisplayName = "ai-prompt-guard: (access) allows message with 'allow' only set, with history")]
    public Task Allows_allow_only_with_history() =>
        ExpectAsync("/allow-only-permit-history", Chat("I think that brie is the best cheese.", "No, cheddar is the best cheese.", "Why cheddar?"), HttpStatusCode.OK);

    [Fact(DisplayName = "ai-prompt-guard: (access) allows message with 'allow' only set, without history")]
    public Task Allows_allow_only_without_history() =>
        ExpectAsync("/allow-only-block-history", Chat("I think that brie is the best cheese.", "No, cheddar is the best cheese.", "Why cheddar?"), HttpStatusCode.OK);

    [Fact(DisplayName = "ai-prompt-guard: (access) allows message with 'deny' only set, permit history")]
    public Task Allows_deny_only_permit_history() =>
        ExpectAsync("/deny-only-permit-history", Chat("I think that leicester is the best cheese.", "No, cheddar is the best cheese.", "Why cheddar?"), HttpStatusCode.OK);

    [Fact(DisplayName = "ai-prompt-guard: (access) blocks message with 'deny' only set, permit history")]
    public Task Blocks_deny_only_permit_history() =>
        ExpectAsync("/deny-only-permit-history", Chat("I think that leicester is the best cheese.", "No, edam is the best cheese.", "Why edam?"), HttpStatusCode.BadRequest);

    [Fact(DisplayName = "ai-prompt-guard: (access) blocks message with 'deny' only set, scan history")]
    public Task Blocks_deny_only_scan_history() =>
        ExpectAsync("/deny-only-block-history", Chat("I think that leicester is the best cheese.", "No, cheddar is the best cheese.", "Why cheddar?"), HttpStatusCode.BadRequest);

    [Fact(DisplayName = "ai-prompt-guard: (access) returns a 500 on a bad regex in allow list")]
    public Task Fails_on_bad_allow_regex() => ExpectAsync("/bad-regex-allow", SystemOnly, HttpStatusCode.InternalServerError);

    [Fact(DisplayName = "ai-prompt-guard: (access) returns a 500 on a bad regex in deny list")]
    public Task Fails_on_bad_deny_regex() => ExpectAsync("/bad-regex-deny", SystemOnly, HttpStatusCode.InternalServerError);

    private async Task ExpectAsync(string path, string body, HttpStatusCode status)
    {
        using var response = await AiRequests.SendAsync(fixture.Environment.Proxy, path, body);

        Assert.Equal(status, response.StatusCode);
    }

    private static string Chat(string first, string answer, string last) =>
        $$"""{"messages":[{"role":"system","content":"You run a cheese shop."},{"role":"user","content":"{{first}}"},{"role":"assistant","content":"{{answer}}"},{"role":"user","content":"{{last}}"}]}""";
}
