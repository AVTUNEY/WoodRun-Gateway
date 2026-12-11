using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Flattening;

internal static class ErrorTrees
{
    public const string MustBeNull = "value must be null";

    public static ErrorTree Copy(ErrorTree source)
    {
        var copy = new ErrorTree();
        foreach (var (key, value) in source.Entries)
        {
            copy.Set(key, Copy(value));
        }

        return copy;
    }

    public static ErrorValue Copy(ErrorValue value) => value is ErrorTree tree ? Copy(tree) : value;

    public static ErrorTree ExtractNullErrors(ErrorTree errors)
    {
        var result = new ErrorTree();
        foreach (var (key, value) in errors.Entries)
        {
            switch (value)
            {
                case ErrorTree nested when ExtractNullErrors(nested) is { IsEmpty: false } extracted:
                    result.Set(key, extracted);
                    break;
                case ErrorMessage { Text: MustBeNull } message:
                    result.Set(key, message);
                    break;
            }
        }

        return result;
    }

    public static ErrorTree Merge(ErrorTree first, ErrorTree second)
    {
        var merged = Copy(first);
        foreach (var (key, value) in second.Entries)
        {
            merged.Set(key, value is ErrorTree tree && merged.GetTree(key) is { } existing ? Merge(existing, tree) : Copy(value));
        }

        return merged;
    }
}
