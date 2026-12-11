using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Validation;

internal sealed class TracingCheck : IConfigurationCheck
{
    private const string Off = "off";

    public void Check(ValidationContext context)
    {
        var instrumentations = context.Values.GetList("tracing_instrumentations");
        if (instrumentations.IsEmpty)
        {
            return;
        }

        foreach (var instrumentation in instrumentations)
        {
            if (!KnownNames.TracingInstrumentations.Contains(instrumentation))
            {
                context.AddError("invalid tracing type: " + instrumentation);
            }
        }

        if (instrumentations.Length > 1 && instrumentations.Contains(Off))
        {
            context.AddError("invalid tracing types: off, other types are mutually exclusive");
        }

        if (context.Values.GetNumber("tracing_sampling_rate") is < 0 or > 1)
        {
            context.AddError("tracing_sampling_rate must be between 0 and 1");
        }
    }
}
