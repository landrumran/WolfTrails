using System.Text;

namespace WolfTrails.Core.Curriculum;

public static class LessonTextGenerator
{
    private static readonly string[] WordWoodland =
    {
        "the wolf", "the fox", "the hare", "the owl", "the pond", "the den",
        "wolf", "fox", "hare", "owl", "trail", "trail", "forest", "woods",
        "wind", "wind", "berry", "logs", "paws", "sees", "sees", "fast",
        "soft", "runs", "runs", "walks", "walks", "finds", "finds", "den"
    };

    public static string Generate(Lesson lesson, long attempt)
    {
        var keySet = KeySetFor(lesson);
        if (keySet.Count <= 1)
            return "wolf forest trail";

        var rng = NewRng(lesson, attempt);

        bool hasWordLetters = keySet.Count(c => char.IsLetter(c)) >= 8;
        bool isLater = lesson.Region is "Word Woodland" or "Capital Peaks" or "Number Ridge" or "Symbol Summit";
        bool lettersOnly = keySet.All(c => c == ' ' || char.IsLetter(c));
        if (isLater && hasWordLetters && lettersOnly && rng.Next(2) == 0)
            return GenerateWords(keySet, rng);

        var symbols = keySet.Where(IsSymbol).ToList();
        bool hasCapital = keySet.Any(char.IsUpper);
        bool isDigitRegion = lesson.Region == "Number Ridge";
        bool hasDigits = keySet.Any(char.IsDigit);
        if (symbols.Count > 0 && !hasCapital && !hasDigits && rng.Next(2) == 0)
            return GenerateSymbols(keySet, symbols, rng);
        if (hasCapital && !hasDigits)
            return GenerateCapitals(keySet, rng);
        if (isDigitRegion && hasDigits)
            return GenerateNumbers(keySet, rng);

        return GeneratePattern(keySet, rng);
    }

    public static long SeedFor(Lesson lesson, long attempt)
    {
        return (long)lesson.Id * 1000000007L + attempt * 7919L;
    }

    private static Random NewRng(Lesson lesson, long attempt)
    {
        long seed = SeedFor(lesson, attempt) % 2147483647L;
        return new Random((int)seed);
    }

    private static HashSet<char> KeySetFor(Lesson lesson)
    {
        var set = new HashSet<char>();
        set.Add(' ');
        foreach (var l in CurriculumData.All.Where(x => x.Id < lesson.Id).ToList())
            foreach (var k in l.NewKeys) set.Add(k.Display[0]);
        foreach (var k in lesson.NewKeys) set.Add(k.Display[0]);
        return set;
    }

    private static bool IsSymbol(char c)
    {
        return !char.IsLetterOrDigit(c) && c != ' '
            && c is '.' or ',' or '/' or ';' or '\'' or '"' or '[' or ']' or '-' or '='
            or '!' or '@' or '#' or '$' or '%' or '^' or '&' or '*' or '(' or ')'
            or '_' or '+' or '~' or '{' or '}' or '|' or '<' or '>' or '?' or ':';
    }

    private static string GenerateWords(HashSet<char> keySet, Random rng)
    {
        var usable = WordWoodland.Where(w => w.All(c => keySet.Contains(c))).ToList();
        if (usable.Count == 0)
            return GeneratePattern(keySet, rng);
        var sb = new StringBuilder();
        int target = 60 + rng.Next(60);
        while (sb.Length < target)
        {
            var word = usable[rng.Next(usable.Count)];
            if (sb.Length > 0) sb.Append(' ');
            if (sb.Length + word.Length > 150) break;
            sb.Append(word);
        }
        return sb.ToString();
    }

    private static string GenerateSymbols(HashSet<char> keySet, List<char> symbols, Random rng)
    {
        var pool = symbols;
        var sb = new StringBuilder();
        int target = 40 + rng.Next(60);
        while (sb.Length < target)
        {
            var c = pool[rng.Next(pool.Count)];
            if (sb.Length > 0 && rng.Next(2) == 0) sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string GenerateCapitals(HashSet<char> keySet, Random rng)
    {
        var caps = keySet.Where(char.IsUpper).ToList();
        var lower = keySet.Where(c => char.IsLetter(c) && char.IsLower(c)).ToList();
        var sb = new StringBuilder();
        int target = 40 + rng.Next(60);
        while (sb.Length < target)
        {
            char c;
            if (caps.Count > 0 && (lower.Count == 0 || rng.Next(2) == 0))
                c = caps[rng.Next(caps.Count)];
            else
                c = lower.Count > 0 ? lower[rng.Next(lower.Count)] : keySet.First(x => x != ' ');
            if (sb.Length > 0 && rng.Next(3) == 0) sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string GenerateNumbers(HashSet<char> keySet, Random rng)
    {
        var digits = keySet.Where(char.IsDigit).ToList();
        if (digits.Count == 0)
            return GeneratePattern(keySet, rng);
        var sb = new StringBuilder();
        int target = 40 + rng.Next(60);
        while (sb.Length < target)
        {
            var c = digits[rng.Next(digits.Count)];
            if (sb.Length > 0 && rng.Next(3) == 0) sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string GeneratePattern(HashSet<char> keySet, Random rng)
    {
        var all = keySet.Where(c => c != ' ').ToList();
        if (all.Count == 0) return "wolf forest trail";
        var sb = new StringBuilder();
        int target = 40 + rng.Next(80);
        char? last = null;
        int repeats = 0;
        while (sb.Length < target)
        {
            char c = all[rng.Next(all.Count)];
            if (last == c && repeats >= 3)
                continue;
            if (c == last) repeats++; else repeats = 1;
            last = c;
            if (sb.Length > 0 && rng.Next(4) == 0)
                sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString();
    }
}
