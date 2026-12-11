using System.Buffers;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal ref struct HmacAuthText(int capacity)
{
    private char[] _buffer = ArrayPool<char>.Shared.Rent(capacity);
    private int _length;

    public readonly ReadOnlySpan<char> Written => _buffer.AsSpan(0, _length);

    public void Append(ReadOnlySpan<char> text)
    {
        Reserve(text.Length);
        text.CopyTo(_buffer.AsSpan(_length));
        _length += text.Length;
    }

    public void AppendLowerAscii(ReadOnlySpan<char> text)
    {
        Reserve(text.Length);
        var target = _buffer.AsSpan(_length, text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            target[index] = char.IsAsciiLetterUpper(text[index]) ? (char)(text[index] | 0x20) : text[index];
        }

        _length += text.Length;
    }

    public readonly void Release() => ArrayPool<char>.Shared.Return(_buffer);

    private void Reserve(int count)
    {
        if (_length + count <= _buffer.Length)
        {
            return;
        }

        var larger = ArrayPool<char>.Shared.Rent(Math.Max(_buffer.Length * 2, _length + count));
        Written.CopyTo(larger);
        ArrayPool<char>.Shared.Return(_buffer);
        _buffer = larger;
    }
}
