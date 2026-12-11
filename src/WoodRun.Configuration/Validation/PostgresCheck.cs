using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration.Validation;

internal sealed class PostgresCheck : IConfigurationCheck
{
    private static readonly string[] _nonNegativeIntegers =
    [
        "pg_max_concurrent_queries", "pg_semaphore_timeout", "pg_keepalive_timeout", "pg_pool_size", "pg_backlog",
        "pg_ro_max_concurrent_queries", "pg_ro_semaphore_timeout", "pg_ro_keepalive_timeout", "pg_ro_pool_size", "pg_ro_backlog",
    ];

    public void Check(ValidationContext context)
    {
        foreach (var property in _nonNegativeIntegers)
        {
            if (context.Values.GetNumber(property) is not { } value)
            {
                continue;
            }

            if (value < 0)
            {
                context.AddError(property + " must be greater than 0");
            }

            if (!LuaNumber.IsInteger(value))
            {
                context.AddError(property + " must be an integer greater than 0");
            }
        }

        if (context.Values.GetNumber("worker_state_update_frequency") is <= 0)
        {
            context.AddError("worker_state_update_frequency must be greater than 0");
        }
    }
}
