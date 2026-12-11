using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Gemini;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class GeminiMultimodalTests
{
    [Fact(DisplayName = "ai-proxy: (unit) gemini multimodal transforms a text type prompt to gemini GOOD")]
    public void Transforms_text_parts()
    {
        var part = GeminiParts.ToGemini(Parse("""{"type":"text","text":"What is in this picture?"}"""));

        Assert.Null(part.Error);
        JsonAssert.Same("""{"text":"What is in this picture?"}""", part.Value!.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini multimodal transforms a text type prompt to gemini BAD MISSING TEXT FIELD")]
    public void Rejects_text_parts_without_text()
    {
        var part = GeminiParts.ToGemini(Parse("""{"type":"text","bad_text_field":"What is in this picture?"}"""));

        Assert.Null(part.Value);
        Assert.Equal("message part type is 'text' but is missing .text block", part.Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini multimodal transforms an image_url type prompt when data is a URL to gemini GOOD")]
    public void Transforms_image_urls()
    {
        var part = GeminiParts.ToGemini(Parse("""{"type":"image_url","image_url":{"url":"https://example.local/image.jpg"}}"""));

        Assert.Null(part.Error);
        JsonAssert.Same("""{"fileData":{"fileUri":"https://example.local/image.jpg","mimeType":"image/generic"}}""", part.Value!.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini multimodal transforms an image_url type prompt when data is a URL to gemini BAD MISSING IMAGE FIELD")]
    public void Rejects_image_parts_without_url()
    {
        var part = GeminiParts.ToGemini(Parse("""{"type":"image_url","image_url":"https://example.local/image.jpg"}"""));

        Assert.Null(part.Value);
        Assert.Equal("message part type is 'image_url' but is missing .image_url.url block", part.Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini multimodal fails to transform a non-mapped multimodal entity type")]
    public void Rejects_unknown_parts()
    {
        var part = GeminiParts.ToGemini(Parse("""{"type":"doesnt_exist","doesnt_exist":"https://example.local/video.mp4"}"""));

        Assert.Null(part.Value);
        Assert.Equal("cannot transform part of type 'doesnt_exist' to Gemini format", part.Error);
    }

    [Fact(DisplayName = "gemini: image URLs shorter than ten bytes cannot be parsed")]
    public void Rejects_short_image_urls()
    {
        var part = GeminiParts.ToGemini(Parse("""{"type":"image_url","image_url":{"url":"data:x"}}"""));

        Assert.Equal("could not decode OpenAI image-part, image URL is less than 10 bytes, which is not parsable", part.Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini multimodal transforms 'describe this image' via URL from openai to gemini")]
    public void Transforms_a_conversation_with_an_image_url()
    {
        var converted = GeminiRequests.ToGemini(UnitSpecSamples.MultimodalImageUrl, null);

        converted.Value!.Remove("generationConfig");
        JsonAssert.Same(Expected("""{"fileData":{"fileUri":"https://example.local/image.jpg","mimeType":"image/generic"}}"""), converted.Value.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini multimodal transforms 'describe this image' via base64 from openai to gemini")]
    public void Transforms_a_conversation_with_inline_data()
    {
        var converted = GeminiRequests.ToGemini(UnitSpecSamples.MultimodalImageBase64, null);

        converted.Value!.Remove("generationConfig");
        JsonAssert.Same(Expected("""{"inlineData":{"data":"Y2F0X3BuZ19oZXJlX2xvbAo=","mimeType":"image/png"}}"""), converted.Value.ToJsonString());
    }

    private static string Expected(string imagePart) => $$"""
        {"contents":[
          {"role":"user","parts":[{"text":"What is in this picture?"},{{imagePart}}]},
          {"role":"model","parts":[{"text":"A picture of a cat."}]},
          {"role":"user","parts":[{"text":"Now draw it wearing a party-hat."}]}]}
        """;

    private static JsonObject Parse(string json) => JsonNode.Parse(json)!.AsObject();
}
