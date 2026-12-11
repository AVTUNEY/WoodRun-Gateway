using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Engine;

internal static class FieldOverlay
{
    public static FieldDefinition Apply(FieldDefinition overlay, FieldDefinition? baseField)
    {
        if (baseField is null)
        {
            return overlay;
        }

        return ApplyValidators(overlay, ApplyShape(overlay, baseField));
    }

    private static FieldDefinition ApplyShape(FieldDefinition overlay, FieldDefinition baseField) => baseField with
    {
        Type = overlay.Type == FieldType.Unset ? baseField.Type : overlay.Type,
        UnknownTypeName = overlay.UnknownTypeName ?? baseField.UnknownTypeName,
        Required = overlay.Required || baseField.Required,
        Nilable = overlay.Nilable || baseField.Nilable,
        Abstract = overlay.Abstract || baseField.Abstract,
        Referenceable = overlay.Referenceable || baseField.Referenceable,
        Default = overlay.Default ?? baseField.Default,
        Err = overlay.Err ?? baseField.Err,
        Elements = overlay.Elements ?? baseField.Elements,
        Keys = overlay.Keys ?? baseField.Keys,
        Values = overlay.Values ?? baseField.Values,
        Fields = overlay.Fields ?? baseField.Fields,
        RecordSchema = overlay.RecordSchema ?? baseField.RecordSchema,
        EntityChecks = overlay.EntityChecks ?? baseField.EntityChecks,
        ShorthandFields = overlay.ShorthandFields ?? baseField.ShorthandFields,
        Reference = overlay.Reference ?? baseField.Reference,
        JsonSchema = overlay.JsonSchema ?? baseField.JsonSchema,
    };

    private static FieldDefinition ApplyValidators(FieldDefinition overlay, FieldDefinition field) => field with
    {
        Eq = overlay.Eq ?? field.Eq,
        Ne = overlay.Ne ?? field.Ne,
        Gt = overlay.Gt ?? field.Gt,
        Between = overlay.Between ?? field.Between,
        LenEq = overlay.LenEq ?? field.LenEq,
        LenMin = overlay.LenMin ?? field.LenMin,
        LenMax = overlay.LenMax ?? field.LenMax,
        Match = overlay.Match ?? field.Match,
        NotMatch = overlay.NotMatch ?? field.NotMatch,
        MatchAll = overlay.MatchAll ?? field.MatchAll,
        MatchNone = overlay.MatchNone ?? field.MatchNone,
        MatchAny = overlay.MatchAny ?? field.MatchAny,
        StartsWith = overlay.StartsWith ?? field.StartsWith,
        OneOf = overlay.OneOf ?? field.OneOf,
        NotOneOf = overlay.NotOneOf ?? field.NotOneOf,
        Timestamp = overlay.Timestamp || field.Timestamp,
        Uuid = overlay.Uuid || field.Uuid,
        IsRegex = overlay.IsRegex || field.IsRegex,
        Contains = overlay.Contains ?? field.Contains,
        MutuallyExclusiveSubsets = overlay.MutuallyExclusiveSubsets ?? field.MutuallyExclusiveSubsets,
        CustomValidator = overlay.CustomValidator ?? field.CustomValidator,
    };
}
