namespace WoodRun.EchoUpstream;

public static class SyslogFrame
{
    private const int HeaderFields = 6;

    public static LogEntry Parse(string datagram)
    {
        ArgumentNullException.ThrowIfNull(datagram);
        if (!datagram.StartsWith('<'))
        {
            return new LogEntry(datagram, []);
        }

        var fields = datagram.Split(' ', HeaderFields + 1);
        var dataEnd = fields.Length > HeaderFields ? fields[HeaderFields].IndexOf("] ", StringComparison.Ordinal) : -1;
        if (dataEnd < 0)
        {
            return new LogEntry(datagram, []);
        }

        var rest = fields[HeaderFields];
        List<KeyValuePair<string, string>> headers =
        [
            KeyValuePair.Create("x-syslog-pri", fields[0]),
            KeyValuePair.Create("x-syslog-app", fields[3]),
            KeyValuePair.Create("x-syslog-procid", fields[4]),
            KeyValuePair.Create("x-syslog-msgid", fields[5]),
            KeyValuePair.Create("x-syslog-data", rest[..(dataEnd + 1)]),
        ];
        return new LogEntry(rest[(dataEnd + 2)..], headers);
    }
}
