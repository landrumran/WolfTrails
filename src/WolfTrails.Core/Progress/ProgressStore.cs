using System.Text.Json;
using System.Text.Json.Serialization;

namespace WolfTrails.Core.Progress;

public sealed record LessonResult(int LessonId, DateTime At, double Accuracy, double Wpm, int Attempts, int CorrectAttempts);
public class ChildProgress
{
    public string ProfileId { get; set; } = "";
    public string Name { get; set; } = "";
    [JsonIgnore]
    public bool IsTestProfile => string.Equals(Name?.Trim(), "ADMIN", StringComparison.OrdinalIgnoreCase);
    public string WolfName { get; set; } = "Willow";
    public Dictionary<int, LessonResult> BestResults { get; set; } = new();
    public Dictionary<int, LessonResult> CompletedLessons { get; set; } = new();
    public string[] EarnedBadges { get; set; } = Array.Empty<string>();
    public string[] EarnedAccessories { get; set; } = Array.Empty<string>();
    public bool SoundEnabled { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public Dictionary<(string region, int level), QuestBestResult> QuestBest { get; set; } = new();
    public int Version { get; set; }
    public ChildProgress() { }
    public ChildProgress(string name, string wolfName, Dictionary<int, LessonResult> best, Dictionary<int, LessonResult> completed, string[] badges, string[] accessories, bool sound, bool reduced, int version)
    {
        Name = name; WolfName = wolfName; BestResults = best; CompletedLessons = completed;
        EarnedBadges = badges; EarnedAccessories = accessories; SoundEnabled = sound; ReducedMotion = reduced; Version = version;
    }
}

public sealed record QuestBestResult(bool Won, int Points, double Accuracy, int Correct, int Attempts, double Wpm = 0, int BestCombo = 0);


public static class ProgressStore
{
    public const int SchemaVersion = 1;
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new QuestKeyConverter() }
    };

    private sealed class QuestKeyConverter : JsonConverter<(string region, int level)>
    {
        public override (string region, int level) Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
            => Parse(reader.GetString()!);
        public override void Write(Utf8JsonWriter writer, (string region, int level) value, JsonSerializerOptions options)
            => writer.WriteStringValue($"{value.region}|{value.level}");
        public override (string region, int level) ReadAsPropertyName(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
            => Parse(reader.GetString()!);
        public override void WriteAsPropertyName(Utf8JsonWriter writer, (string region, int level) value, JsonSerializerOptions options)
            => writer.WritePropertyName($"{value.region}|{value.level}");
        private static (string, int) Parse(string value)
        {
            int separator = value.LastIndexOf('|');
            if (separator < 0 || !int.TryParse(value[(separator + 1)..], out int level))
                throw new JsonException("Invalid quest key.");
            return (value[..separator], level);
        }
    }

    public static string DataDirectory { get; } =
        Environment.GetEnvironmentVariable("WOLFTRAILS_DATA_DIR") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WolfTrails");

    public static string PrimaryPath { get; } = Path.Combine(DataDirectory, "progress.json");
    public static string BackupPath { get; } = Path.Combine(DataDirectory, "progress.backup.json");

    public static ChildProgress LoadOrCreate(string childName = "Learner")
    {
        foreach (string path in new[] { PrimaryPath, BackupPath })
        {
            try { if (LoadFile(path) is { } progress) return progress; }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        }
        return new ChildProgress(
            childName, "Willow",
            new Dictionary<int, LessonResult>(), new Dictionary<int, LessonResult>(),
            Array.Empty<string>(), Array.Empty<string>(),
            true, false, SchemaVersion);
    }

    public static void Save(ChildProgress progress)
    {
        string primary = PathFor(progress.ProfileId);
        string backup = primary.Replace("progress.json", "progress.backup.json");
        Directory.CreateDirectory(Path.GetDirectoryName(primary)!);
        progress.Version = SchemaVersion;
        string temp = primary + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(progress, Json));
        if (File.Exists(primary)) File.Copy(primary, backup, overwrite: true);
        File.Move(temp, primary, overwrite: true);
    }

    public static string PathFor(string id)
    {
        if (id.Length == 0) return PrimaryPath;
        if (id != "legacy" && !Guid.TryParseExact(id, "N", out _)) throw new ArgumentException("Invalid profile ID.");
        return Path.Combine(DataDirectory, "Profiles", id, "progress.json");
    }

    public static ChildProgress LoadProfile(string id)
    {
        string path = PathFor(id);
        foreach (string candidate in new[] { path, path.Replace("progress.json", "progress.backup.json") })
        {
            try { if (LoadFile(candidate) is { } progress) { progress.ProfileId = id; return progress; } }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        }
        throw new InvalidDataException("This profile could not be recovered. Its files have not been changed.");
    }

    public static IReadOnlyList<ChildProgress> Profiles()
    {
        var list = new List<ChildProgress>();
        string folder = Path.Combine(DataDirectory, "Profiles");
        // Copy the original single-child save once; leave its original files untouched.
        if ((File.Exists(PrimaryPath) || File.Exists(BackupPath)) && !Directory.Exists(Path.GetDirectoryName(PathFor("legacy"))))
        {
            var old = LoadOrCreate(); old.ProfileId = "legacy"; Save(old);
        }
        if (Directory.Exists(folder))
            foreach (string directory in Directory.GetDirectories(folder))
            {
                try { list.Add(LoadProfile(Path.GetFileName(directory))); }
                catch (Exception ex) when (ex is InvalidDataException or ArgumentException) { }
            }
        return list.OrderBy(p => p.Name).ToList();
    }

    public static ChildProgress CreateProfile(string name)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 40) throw new ArgumentException("Please enter a name (1–40 characters).");
        var profile = new ChildProgress { ProfileId = Guid.NewGuid().ToString("N"), Name = name, Version = SchemaVersion };
        Save(profile); return profile;
    }

    public static void Reset(ChildProgress profile)
    {
        profile.BestResults.Clear(); profile.CompletedLessons.Clear(); profile.QuestBest.Clear();
        profile.EarnedBadges = Array.Empty<string>(); profile.EarnedAccessories = Array.Empty<string>();
        Save(profile); Save(profile); // Both recovery copies must reflect the confirmed reset.
    }

    public static void RecordCompletion(ChildProgress progress, LessonResult result)
    {
        if (!progress.CompletedLessons.ContainsKey(result.LessonId)
            || result.Accuracy >= (progress.CompletedLessons[result.LessonId]?.Accuracy ?? 0))
        {
            progress.CompletedLessons[result.LessonId] = result;
        }
        if (!progress.BestResults.ContainsKey(result.LessonId)
            || result.Accuracy > progress.BestResults[result.LessonId].Accuracy)
        {
            progress.BestResults[result.LessonId] = result;
        }
    }

    private static ChildProgress? LoadFile(string path)
    {
        if (!File.Exists(path)) return null;
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<ChildProgress>(json, Json);
    }
}
