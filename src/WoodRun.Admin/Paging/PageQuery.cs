using WoodRun.Admin.Arguments;
using WoodRun.Admin.Entities;
using WoodRun.Schema.Errors;

namespace WoodRun.Admin.Paging;

internal sealed record PageQuery
{
    public const int DefaultPageSize = 100;
    public const int MaximumPageSize = 1000;

    private const string SizeArgument = "size";
    private const string OffsetArgument = "offset";

    public int Size { get; init; } = DefaultPageSize;

    public string? SizeText { get; init; }

    public byte[]? Offset { get; init; }

    public string? OffsetText { get; init; }

    public TagFilter? Tags { get; init; }

    public string? TagsText { get; init; }

    public static (PageQuery? Query, DaoError? Error) Parse(LuaTable arguments, AdminEntity entity, bool checkSizeRange = true)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        string? tagsText = null;
        if (entity.HasTags && arguments[AdminEntity.TagsField] is { } tags)
        {
            tagsText = FirstTag(tags);
            if (tagsText is null)
            {
                return (null, DaoError.InvalidOptions(AdminEntity.TagsField, "cannot be null"));
            }
        }

        var sizeText = arguments[SizeArgument] as string;
        var (size, sizeError) = ParseSize(arguments[SizeArgument], checkSizeRange);
        if (sizeError is not null)
        {
            return (null, sizeError);
        }

        var (filter, tagsError) = ParseTags(tagsText);
        if (tagsError is not null)
        {
            return (null, tagsError);
        }

        var offsetText = arguments[OffsetArgument] as string;
        return (new PageQuery { Size = size, SizeText = sizeText, OffsetText = offsetText, Tags = filter, TagsText = tagsText }, null);
    }

    private static string? FirstTag(object tags) => tags switch
    {
        LuaTable table when table.Length() > 0 => table[1] as string,
        string { Length: > 0 } text => text,
        _ => null,
    };

    private static (int Size, DaoError? Error) ParseSize(object? value, bool checkRange)
    {
        if (value is null)
        {
            return (DefaultPageSize, null);
        }

        if (value is not string text || LuaNumber.Parse(text) is not { } size)
        {
            return (0, DaoError.InvalidSize("size must be a number"));
        }

        if (checkRange && (Math.Floor(size) != size || size < 1 || size > MaximumPageSize))
        {
            return (0, DaoError.InvalidSize($"size must be an integer between 1 and {MaximumPageSize}"));
        }

        return ((int)Math.Clamp(size, int.MinValue, int.MaxValue), null);
    }

    private static (TagFilter? Filter, DaoError? Error) ParseTags(string? text)
    {
        if (text is null)
        {
            return (null, null);
        }

        var filter = TagFilter.Parse(text);
        if (filter is null)
        {
            return (null, DaoError.InvalidOptions(AdminEntity.TagsField, "invalid filter syntax"));
        }

        return filter.Tags.Count > TagFilter.MaximumTags
            ? (null, DaoError.InvalidOptions(AdminEntity.TagsField, $"cannot query more than {TagFilter.MaximumTags} tags"))
            : (filter, null);
    }
}
