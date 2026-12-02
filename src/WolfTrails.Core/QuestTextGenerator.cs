using System.Text;

namespace WolfTrails.Core;

public enum QuestKind { Obstacle, Rival, Orb, Trap, Leap }

public readonly record struct QuestChallenge(QuestKind Kind, string Prompt, int Points);

public static class QuestTextGenerator
{
    private static readonly string[] Words =
    {
        "wolf", "forest", "trail", "den", "wind", "moon", "river", "stone",
        "pine", "snow", "star", "path", "claw", "pack", "hunt", "rest",
        "oasis", "rock", "sand", "stone", "spirit", "guard", "gate", "bridge"
    };

    private static readonly char[] FullChars =
    {
        'a','b','c','d','e','f','g','h','i','j','k','l','m','n','o','p','q','r','s','t','u','v','w','x','y','z',
        '1','2','3','4','5','6','7','8','9','0',',','.','!','?','_','\''
    };

    public static string? KeysForRegion(string region)
    {
        var last = CurriculumData.All.LastOrDefault(l => l.Region == region);
        if (last.Id == 0) return null;
        return new string(CurriculumData.All.Where(l => l.Id <= last.Id)
            .SelectMany(l => l.NewKeys).Select(k => k.Display[0]).Append(' ').Distinct().ToArray());
    }

    public static string GenerateFor(QuestKind kind, long seed, string? restriction = null)
    {
        var rng = new Random((int)(seed % 2147483647L));
        char[] pool = restriction is null
            ? "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789`~!@#$%^&*()-_=+[]{}\\|;:'\",.<>/?".ToCharArray()
            : restriction.Distinct().ToArray();
        if (pool.Length == 0) pool = FullChars;
        var sb = new StringBuilder();
        int target = kind switch
        {
            QuestKind.Rival => 3 + rng.Next(2),        // rivals get the toughest bubble
            QuestKind.Orb => 2 + rng.Next(2),
            QuestKind.Leap => 2,
            QuestKind.Trap => 2,
            _ => 2 + rng.Next(3)
        };
        for (int i = 0; i < target; i++)
            sb.Append(pool[rng.Next(pool.Length)]);
        return sb.ToString();
    }

    // Short readable groups make a longer trail without requiring one huge bubble.
    public static string GenerateTrailPrompt(QuestKind kind, long seed, string? restriction, int length = 14)
    {
        if (length < 1 || length > 80) throw new ArgumentOutOfRangeException(nameof(length));
        var text = new StringBuilder();
        int group = 0;
        while (text.Length < length)
        {
            if (text.Length > 0 && (restriction is null || restriction.Contains(' '))) text.Append(' ');
            text.Append(GenerateFor(kind, seed + group++ * 131L, restriction));
        }
        return text.ToString(0, length);
    }

    public static string GenerateSentence(long seed, int wordCount)
    {
        var rng = new Random((int)(seed % 2147483647L));
        var sb = new StringBuilder();
        for (int i = 0; i < wordCount; i++)
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(Words[rng.Next(Words.Length)]);
        }
        return sb.ToString();
    }

    public static long SeedFor(string region, int index, int salt)
    {
        long h = 17L;
        foreach (var c in region) h = h * 31 + c;
        return h * 1000003L + index * 7919L + salt * 131L;
    }
}
