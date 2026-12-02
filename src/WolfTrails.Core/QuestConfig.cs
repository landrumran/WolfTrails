public sealed class QuestConfig
{
    public string Title { get; init; } = "";
    public string Story { get; init; } = "";
    public double Distance { get; init; } = 1;
    public int Obstacles { get; init; } = 4;
    public int ObstaclePoints { get; init; } = 5;
    public int RivalCount { get; init; } = 1;
    public int RivalPoints { get; init; } = 10;
    public int OrbCount { get; init; } = 1;
    public int OrbPoints { get; init; } = 5;
    public int TrapCount { get; init; } = 1;
    public int LeapCount { get; init; } = 1;
    public (string, string)[] ChallengeKeys { get; init; } = Array.Empty<(string, string)>();
}