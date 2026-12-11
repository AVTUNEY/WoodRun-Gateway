using System.Globalization;
using System.Text;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal static class ResponseRatelimitingResp
{
    public static async Task<IReadOnlyList<string>?> ReadCommandAsync(Stream stream, CancellationToken cancellationToken)
    {
        var header = await ReadLineAsync(stream, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var count = int.Parse(header.AsSpan(1), CultureInfo.InvariantCulture);
        var arguments = new List<string>(count);
        for (var index = 0; index < count; index++)
        {
            var length = int.Parse((await ReadLineAsync(stream, cancellationToken))!.AsSpan(1), CultureInfo.InvariantCulture);
            var buffer = new byte[length + 2];
            await stream.ReadExactlyAsync(buffer, cancellationToken);
            arguments.Add(Encoding.UTF8.GetString(buffer, 0, length));
        }

        return arguments;
    }

    private static async Task<string?> ReadLineAsync(Stream stream, CancellationToken cancellationToken)
    {
        var line = new StringBuilder();
        var single = new byte[1];
        while (true)
        {
            if (await stream.ReadAsync(single, cancellationToken) == 0)
            {
                return null;
            }

            if (single[0] == '\n' && line.Length > 0 && line[^1] == '\r')
            {
                return line.ToString(0, line.Length - 1);
            }

            line.Append((char)single[0]);
        }
    }
}
