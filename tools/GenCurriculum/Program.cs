using System.Text.Json;
using WolfTrails.Core;
using WolfTrails.Core.Curriculum;

string outPath = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "Curriculum", "curriculum.json");
Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
var file = CurriculumFileConverter.FromCore(CurriculumData.All);
File.WriteAllText(outPath, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"wrote {outPath} with {file.Lessons.Length} lessons");
