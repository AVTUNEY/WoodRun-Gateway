using WoodRun.Pdk.Tracing.Instrumentation;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OtlpAttributes
{
    private readonly OtlpMessage _value = new();
    private readonly OtlpMessage _pair = new();

    public void Write(OtlpMessage message, int field, SpanTag tag)
    {
        _value.Reset();
        if (tag.Text is { } text)
        {
            _value.Text(1, text);
        }
        else if (tag.Key == "http.status_code")
        {
            _value.Integer(3, tag.Number);
        }
        else
        {
            _value.Fixed(4, BitConverter.DoubleToInt64Bits(tag.Number));
        }

        _pair.Reset();
        _pair.Text(1, tag.Key);
        _pair.Message(2, _value);
        message.Message(field, _pair);
    }
}
