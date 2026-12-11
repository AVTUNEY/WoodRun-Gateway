namespace WoodRun.Configuration.Validation;

internal interface IConfigurationCheck
{
    void Check(ValidationContext context);
}
