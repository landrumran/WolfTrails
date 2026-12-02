using System.Text.Json;
using System.Text.Json.Serialization;

namespace WolfTrails.Core.Curriculum;

public sealed record KeyDefinition(string Display, string Label, Finger Finger);
public sealed record LessonDefinition(int Id, string Region, string Title, string Instruction, string Text, string[] NewKeys);
public sealed record CurriculumFile(string[] Regions, LessonDefinition[] Lessons);

public static class CurriculumStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string DefaultPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Curriculum", "curriculum.json");

    public static CurriculumFile Load(string? path = null)
    {
        var json = File.ReadAllText(path ?? DefaultPath);
        var file = JsonSerializer.Deserialize<CurriculumFile>(json, Options)
            ?? throw new InvalidDataException("curriculum.json could not be parsed.");
        if (file.Lessons.Length != CurriculumData.All.Count)
            throw new InvalidDataException("curriculum.json must contain exactly 40 lessons.");
        return file;
    }

    public static void Validate(string? path = null)
    {
        var file = Load(path ?? DefaultPath);
        var seen = new HashSet<string>();
        var allowed = new HashSet<string> { "space" };
        foreach (var lesson in file.Lessons.OrderBy(l => l.Id))
        {
            foreach (var key in lesson.NewKeys)
                allowed.Add(key);
            foreach (var ch in lesson.Text.Distinct())
            {
                string token = TokenFor(ch);
                if (!allowed.Contains(token))
                    throw new InvalidDataException(
                        $"Lesson {lesson.Id} uses '{token}' before it is introduced.");
            }
            if (!seen.Add(lesson.Title))
                throw new InvalidDataException($"Duplicate lesson title: {lesson.Title}");
        }
    }

    private static string TokenFor(char ch) => ch switch
    {
        ' ' => "space",
        _ => ch.ToString()
    };
}

public static class CurriculumFileConverter
{
    public static CurriculumFile FromCore(IReadOnlyList<Lesson> lessons)
    {
        var regions = lessons.Select(l => l.Region).Distinct().ToArray();
        var defs = lessons.Select(l => new LessonDefinition(
            l.Id, l.Region, l.Title, l.Instruction, l.Text,
            l.NewKeys.Select(k => k.Display == " " ? "space" : k.Display).ToArray())).ToArray();
        return new CurriculumFile(regions, defs);
    }
}
