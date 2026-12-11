using WoodRun.Schema.Errors;

namespace WoodRun.Schema.Engine;

internal sealed class ValidationRun(SchemaRegistry registry, bool isUpdate)
{
    public SchemaRegistry Registry { get; } = registry;

    public bool IsUpdate { get; } = isUpdate;

    public string RequiredForEntityCheck => IsUpdate
        ? ValidationMessages.RequiredForEntityCheck + ValidationMessages.UpdatingSuffix
        : ValidationMessages.RequiredForEntityCheck;

    public string AtLeastOneOf => IsUpdate
        ? ValidationMessages.UpdatingPrefix + ValidationMessages.AtLeastOneOf
        : ValidationMessages.AtLeastOneOf;

    public string ConditionalAtLeastOneOf => IsUpdate
        ? ValidationMessages.UpdatingPrefix + ValidationMessages.ConditionalAtLeastOneOf
        : ValidationMessages.ConditionalAtLeastOneOf;
}
