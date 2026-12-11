using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Anthropic;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class AnthropicStreamTests
{
    private const string Stream = """
        event: message_start
        data: {"type":"message_start","message":{"id":"msg_013NVLwA2ypoPDJAxqC3G7wg","type":"message","role":"assistant","model":"claude-2.1","stop_sequence":null,"usage":{"input_tokens":15,"output_tokens":1},"content":[],"stop_reason":null}          }

        event: content_block_start
        data: {"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}    }

        event: ping
        data: {"type": "ping"}

        event: content_block_delta
        data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"1"}       }

        event: content_block_delta
        data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":" +"}               }

        event: content_block_stop
        data: {"type":"content_block_stop","index":0           }

        event: message_delta
        data: {"type":"message_delta","delta":{"stop_reason":"end_turn","stop_sequence":null},"usage":{"output_tokens":9}}

        event: message_stop
        data: {"type":"message_stop"}

        """;

    private static readonly AnthropicDriver _driver = new(TestDrivers.Services);

    [Fact(DisplayName = "anthropic: stream events become OpenAI chunks with token usage")]
    public void Translates_a_stream()
    {
        var events = new LlmFrameParser().Parse(Encoding.UTF8.GetBytes(Stream.ReplaceLineEndings("\n")), LlmStreamContentTypes.EventStream).Value!;
        var state = new LlmStreamState();

        var frames = events.Select(streamEvent => _driver.FromStreamEvent(streamEvent, AnthropicFormatTests.Model(), LlmRouteTypes.Chat, state)).ToList();

        Assert.Equal(8, frames.Count);
        JsonAssert.Same(
            """{"choices":[{"delta":{"content":"","role":"assistant"},"index":0,"logprobs":null}],"id":"msg_013NVLwA2ypoPDJAxqC3G7wg","model":"claude-2.1","object":"chat.completion.chunk","system_fingerprint":null}""",
            frames[0].Formatted!);
        Assert.Equal(new LlmTokenUsage(15, 1), frames[0].Usage);
        JsonAssert.Same(
            """{"choices":[{"delta":{"content":""},"index":0,"finish_reason":null,"logprobs":null}],"id":"msg_013NVLwA2ypoPDJAxqC3G7wg","model":"claude-2.1","object":"chat.completion.chunk"}""",
            frames[1].Formatted!);
        Assert.Equal(new LlmStreamFrame(null), frames[2]);
        Assert.Equal(" +", JsonNode.Parse(frames[4].Formatted!)!["choices"]![0]!["delta"]!["content"]!.GetValue<string>());
        Assert.Equal(new LlmStreamFrame(null), frames[5]);
        Assert.Equal(new LlmStreamFrame(null, null, new LlmTokenUsage(null, 9)), frames[6]);
        Assert.Equal("[DONE]", frames[7].Formatted);
    }

    [Fact(DisplayName = "anthropic: stream deltas before message_start carry no id")]
    public void Omits_the_id_without_message_start()
    {
        var delta = new SseEvent("content_block_delta", null, """{"delta":{"text":"x"}}""");

        var frame = _driver.FromStreamEvent(delta, AnthropicFormatTests.Model(), LlmRouteTypes.Chat);

        Assert.Null(JsonNode.Parse(frame.Formatted!)!["id"]);
    }

    [Fact(DisplayName = "anthropic: malformed stream events report errors")]
    public void Reports_stream_errors()
    {
        var model = AnthropicFormatTests.Model();

        Assert.Equal(
            "transformation failed from type anthropic://stream/llm/v1/chat: transformation to stream event failed or empty stream event received",
            _driver.FromStreamEvent(new SseEvent(Data: "{}"), model, LlmRouteTypes.Chat).Error);
        Assert.Equal(
            "transformation failed from type anthropic://stream/llm/v1/chat: message_start is missing the metadata block",
            _driver.FromStreamEvent(new SseEvent("message_start", null, "{}"), model, LlmRouteTypes.Chat).Error);
        Assert.Equal(
            "transformation failed from type anthropic://stream/llm/v1/chat: message_delta is missing the metadata block",
            _driver.FromStreamEvent(new SseEvent("message_delta", null, "{}"), model, LlmRouteTypes.Chat).Error);
        Assert.Equal(
            "no transformer available from format anthropic://stream/llm/v1/completions",
            _driver.FromStreamEvent(new SseEvent("message_stop", null, "{}"), model, LlmRouteTypes.Completions).Error);
    }
}
