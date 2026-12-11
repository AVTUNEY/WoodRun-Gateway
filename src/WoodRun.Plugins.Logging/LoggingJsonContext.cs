using System.Text.Json.Serialization;
using WoodRun.Plugins.Logging.FileLog;

namespace WoodRun.Plugins.Logging;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(FileLogConfig))]
[JsonSerializable(typeof(HttpLog.HttpLogConfig))]
[JsonSerializable(typeof(TcpLog.TcpLogConfig))]
[JsonSerializable(typeof(UdpLog.UdpLogConfig))]
[JsonSerializable(typeof(Syslog.SyslogConfig))]
[JsonSerializable(typeof(Loggly.LogglyConfig))]
internal sealed partial class LoggingJsonContext : JsonSerializerContext;
