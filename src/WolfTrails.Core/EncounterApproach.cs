namespace WolfTrails.Core;

/// <summary>Active-time approach clock. A close call retries the encounter, never grants progress.</summary>
public sealed class EncounterApproach
{
    public double DurationSeconds { get; }
    public double RemainingSeconds { get; private set; }
    public double FractionRemaining => RemainingSeconds / DurationSeconds;

    public EncounterApproach(int characters, int level)
    {
        if (characters <= 0) throw new ArgumentOutOfRangeException(nameof(characters));
        DurationSeconds = 8 + characters / (1 + Math.Clamp(level - 1, 0, 9) * .25);
        RemainingSeconds = DurationSeconds;
    }

    public bool Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        RemainingSeconds = Math.Max(0, RemainingSeconds - seconds);
        return RemainingSeconds == 0;
    }

    public void Retry() => RemainingSeconds = DurationSeconds;
}
