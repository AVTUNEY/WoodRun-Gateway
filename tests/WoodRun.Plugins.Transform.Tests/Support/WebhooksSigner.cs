using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class WebhooksSigner
{
    public const string Secret = "MfKQ9r8GKYqrTwjUPD8ILPZIo2LaLaSw";
    public const string MessageId = "msg_p5jXN8AQM9LWM0D4loKWxJek";

    public static DateTimeOffset Now { get; } = new(2026, 12, 10, 12, 0, 0, 250, TimeSpan.Zero);

    public static long NowSeconds { get; } = Now.ToUnixTimeSeconds();

    public static string Timestamp(long seconds) => seconds.ToString(CultureInfo.InvariantCulture);

    public static string Sign(string secret, string id, string timestamp, string payload)
    {
        var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{id}.{timestamp}.{payload}"));
        return "v1," + Convert.ToBase64String(digest);
    }

    public static string Sign(string timestamp, string payload) => Sign(Secret, MessageId, timestamp, payload);
}
