namespace TrollIt.Domain.ScriptCalls;

/// <summary>
/// Business limits on script calls over a rolling 24-hour window. The values are the product rules
/// (dynamic 24, static 10, counters 4) and are enforced here, not in configuration.
/// </summary>
public sealed record TrollScriptCallLimits
{
    public const int MaxDynamicLimit = 24;
    public const int MaxStaticLimit = 10;
    public const int MaxCounterLimit = 4;

    public TrollScriptCallLimits(int dynamicLimit, int staticLimit, int counterLimit)
    {
        if (dynamicLimit is < 0 or > MaxDynamicLimit
            || staticLimit is < 0 or > MaxStaticLimit
            || counterLimit is < 0 or > MaxCounterLimit)
        {
            throw new TrollScriptCallLimitOutOfRangeException();
        }

        DynamicLimit = dynamicLimit;
        StaticLimit = staticLimit;
        CounterLimit = counterLimit;
    }

    public int DynamicLimit { get; }

    public int StaticLimit { get; }

    public int CounterLimit { get; }
}

public sealed class TrollScriptCallLimitOutOfRangeException : Exception { }

public sealed record TrollScriptCallCategoryUsage(long CallsLast24Hours, int Limit)
{
    public void EnsureCanCall(TrollScriptCallCategory category)
    {
        if (CallsLast24Hours >= Limit)
        {
            throw new TrollScriptCallLimitExceededException(category);
        }
    }
}

public sealed record TrollScriptCallUsage(
    TrollScriptCallCategoryUsage Dynamic,
    TrollScriptCallCategoryUsage Static,
    TrollScriptCallCategoryUsage Counters,
    TrollScriptCallLimits Limits);
