namespace WoodRun.Plugins.Auth.HmacAuth;

internal static class HmacAuthHttpDate
{
    private const long Failed = -1;
    private const int MinimumLength = 18;
    private const int MinimumAsctimeTail = 14;
    private const int February = 1;
    private const long SecondsPerDay = 86400;
    private const long DaysBeforeEpoch = 719527 - 31 - 28;

    private static readonly int[] _monthDays = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    public static bool TryParse(ReadOnlySpan<char> value, out long seconds)
    {
        seconds = Parse(value);
        return seconds != Failed;
    }

    private static long Parse(ReadOnlySpan<char> value)
    {
        var position = SkipWeekday(value, out var format);
        if (value.Length - position < MinimumLength)
        {
            return Failed;
        }

        var day = 0;
        if (format != HmacAuthDateFormat.Asctime && !TryReadDayFirst(value, ref position, out day, out format))
        {
            return Failed;
        }

        if (Month(value, position) is not { } month || !TryReadYearAfterMonth(value, ref position, format, out var year))
        {
            return Failed;
        }

        if (format == HmacAuthDateFormat.Asctime && !TryReadAsctimeDay(value, ref position, out day))
        {
            return Failed;
        }

        if (!TryReadClock(value, ref position, out var hour, out var minute, out var second))
        {
            return Failed;
        }

        if (format == HmacAuthDateFormat.Asctime && !TryReadAsctimeYear(value, position, out year))
        {
            return Failed;
        }

        return IsValidDate(day, month, year, hour, minute, second) ? Seconds(day, month, year, hour, minute, second) : Failed;
    }

    private static int SkipWeekday(ReadOnlySpan<char> value, out HmacAuthDateFormat format)
    {
        format = HmacAuthDateFormat.Unknown;
        var position = 0;
        for (; position < value.Length; position++)
        {
            if (value[position] == ',')
            {
                break;
            }

            if (value[position] == ' ')
            {
                format = HmacAuthDateFormat.Asctime;
                break;
            }
        }

        for (position++; position < value.Length && value[position] == ' '; position++)
        {
        }

        return position;
    }

    private static bool TryReadDayFirst(ReadOnlySpan<char> value, ref int position, out int day, out HmacAuthDateFormat format)
    {
        format = HmacAuthDateFormat.Unknown;
        if (!TryDigits(value, position, 2, out day))
        {
            return false;
        }

        position += 2;
        format = At(value, position) switch
        {
            ' ' when value.Length - position >= MinimumLength => HmacAuthDateFormat.Rfc822,
            '-' => HmacAuthDateFormat.Rfc850,
            _ => HmacAuthDateFormat.Unknown,
        };
        position++;
        return format != HmacAuthDateFormat.Unknown;
    }

    private static int? Month(ReadOnlySpan<char> value, int position) => At(value, position) switch
    {
        'J' => At(value, position + 1) == 'a' ? 0 : At(value, position + 2) == 'n' ? 5 : 6,
        'F' => 1,
        'M' => At(value, position + 2) == 'r' ? 2 : 4,
        'A' => At(value, position + 1) == 'p' ? 3 : 7,
        'S' => 8,
        'O' => 9,
        'N' => 10,
        'D' => 11,
        _ => null,
    };

    private static bool TryReadYearAfterMonth(ReadOnlySpan<char> value, ref int position, HmacAuthDateFormat format, out int year)
    {
        year = 0;
        position += 3;
        var separator = At(value, position);
        if ((format == HmacAuthDateFormat.Rfc822 && separator != ' ') || (format == HmacAuthDateFormat.Rfc850 && separator != '-'))
        {
            return false;
        }

        position++;
        if (format == HmacAuthDateFormat.Rfc822)
        {
            position += 4;
            return TryDigits(value, position - 4, 4, out year);
        }

        if (format == HmacAuthDateFormat.Rfc850)
        {
            position += 2;
            var read = TryDigits(value, position - 2, 2, out year);
            year += year < 70 ? 2000 : 1900;
            return read;
        }

        return true;
    }

    private static bool TryReadAsctimeDay(ReadOnlySpan<char> value, ref int position, out int day)
    {
        day = 0;
        if (At(value, position) == ' ')
        {
            position++;
        }

        if (!TryDigits(value, position, 1, out day))
        {
            return false;
        }

        position++;
        if (At(value, position) != ' ')
        {
            if (!TryDigits(value, position, 1, out var units))
            {
                return false;
            }

            day = (day * 10) + units;
            position++;
        }

        return value.Length - position >= MinimumAsctimeTail;
    }

    private static bool TryReadClock(ReadOnlySpan<char> value, ref int position, out int hour, out int minute, out int second)
    {
        hour = 0;
        minute = 0;
        second = 0;
        var valid = At(value, position) == ' ' && TryDigits(value, position + 1, 2, out hour)
            && At(value, position + 3) == ':' && TryDigits(value, position + 4, 2, out minute)
            && At(value, position + 6) == ':' && TryDigits(value, position + 7, 2, out second);
        position += 9;
        return valid;
    }

    private static bool TryReadAsctimeYear(ReadOnlySpan<char> value, int position, out int year)
    {
        year = 0;
        return At(value, position) == ' ' && TryDigits(value, position + 1, 4, out year);
    }

    private static bool IsValidDate(int day, int month, int year, int hour, int minute, int second)
    {
        if (hour > 23 || minute > 59 || second > 59)
        {
            return false;
        }

        if (day == 29 && month == February)
        {
            return (year & 3) == 0 && (year % 100 != 0 || year % 400 == 0);
        }

        return day <= _monthDays[month];
    }

    private static long Seconds(int day, int month, int year, int hour, int minute, int second)
    {
        long shiftedYear = year;
        long shiftedMonth = month;
        if (--shiftedMonth <= 0)
        {
            shiftedMonth += 12;
            shiftedYear -= 1;
        }

        var days = (365 * shiftedYear) + (shiftedYear / 4) - (shiftedYear / 100) + (shiftedYear / 400)
            + (367 * shiftedMonth / 12) - 30 + day - 1 - DaysBeforeEpoch;
        return (days * SecondsPerDay) + (hour * 3600L) + (minute * 60L) + second;
    }

    private static bool TryDigits(ReadOnlySpan<char> value, int position, int count, out int number)
    {
        number = 0;
        for (var index = position; index < position + count; index++)
        {
            var digit = At(value, index);
            if (digit is < '0' or > '9')
            {
                return false;
            }

            number = (number * 10) + (digit - '0');
        }

        return true;
    }

    private static char At(ReadOnlySpan<char> value, int position) =>
        (uint)position < (uint)value.Length ? value[position] : '\0';
}
