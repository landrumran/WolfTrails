namespace WolfTrails.Core;

public enum Finger { LeftPinky, LeftRing, LeftMiddle, LeftIndex, LeftThumb, RightIndex, RightMiddle, RightRing, RightPinky, RightThumb, Any }

public readonly record struct KeySpec(string Display, string Description, Finger Finger, bool IsShifted, bool IsCapitalsLesson);

public readonly record struct Lesson(
    int Id,
    string Region,
    string Title,
    string Story,
    string Instruction,
    string Text,
    IEnumerable<KeySpec> NewKeys,
    long Attempt = 0)
{
    public string RegionTitle => Region;
}

public static class CurriculumData
{
    private static readonly (char c, string d, Finger f, bool shifted, bool caps)[][] KeySets =
    {
        new (char, string, Finger, bool, bool)[]
        {
            ('f', "F (left index)", Finger.LeftIndex, false, false),
            ('j', "J (right index)", Finger.RightIndex, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('d', "D (left middle)", Finger.LeftMiddle, false, false),
            ('k', "K (right middle)", Finger.RightMiddle, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('s', "S (left ring)", Finger.LeftRing, false, false),
            ('l', "L (right ring)", Finger.RightRing, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('a', "A (left pinky)", Finger.LeftPinky, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('g', "G (left index)", Finger.LeftIndex, false, false),
            ('h', "H (right index)", Finger.RightIndex, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('e', "E (left pinky)", Finger.LeftPinky, false, false),
            ('i', "I (right pinky)", Finger.RightPinky, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('r', "R (left ring)", Finger.LeftRing, false, false),
            ('u', "U (right ring)", Finger.RightRing, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('t', "T (left middle)", Finger.LeftMiddle, false, false),
            ('y', "Y (right middle)", Finger.RightMiddle, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('q', "Q (left pinky)", Finger.LeftPinky, false, false),
            ('w', "W (left index)", Finger.LeftIndex, false, false),
            ('o', "O (right index)", Finger.RightIndex, false, false),
            ('p', "P (right pinky)", Finger.RightPinky, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('c', "C (left pinky)", Finger.LeftPinky, false, false),
            (',', "comma (left thumb)", Finger.LeftThumb, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('v', "V (left ring)", Finger.LeftRing, false, false),
            ('m', "M (right ring)", Finger.RightRing, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('b', "B (left middle)", Finger.LeftMiddle, false, false),
            ('n', "N (right middle)", Finger.RightMiddle, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('z', "Z (left pinky)", Finger.LeftPinky, false, false),
            ('x', "X (left index)", Finger.LeftIndex, false, false),
            ('.', "period (right ring)", Finger.RightRing, false, false),
            ('/', "slash (right pinky)", Finger.RightPinky, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            (' ', "space (both thumbs)", Finger.Any, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('F', "capital F (left Shift)", Finger.LeftIndex, true, true),
            ('J', "capital J (right Shift)", Finger.RightIndex, true, true),
            ('W', "capital W (left Shift)", Finger.LeftIndex, true, true),
            ('L', "capital L (right Shift)", Finger.RightRing, true, true),
            ('H', "capital H (right Shift)", Finger.RightIndex, true, true),
            ('T', "capital T (left middle)", Finger.LeftMiddle, true, true),
        },
        new (char, string, Finger, bool, bool)[]
        {
            ('1', "1 (left pinky)", Finger.LeftPinky, false, false),
            ('2', "2 (left ring)", Finger.LeftRing, false, false),
            ('3', "3 (left middle)", Finger.LeftMiddle, false, false),
            ('4', "4 (left index)", Finger.LeftIndex, false, false),
            ('5', "5 (left index)", Finger.LeftIndex, false, false),
            ('6', "6 (right index)", Finger.RightIndex, false, false),
            ('7', "7 (right index)", Finger.RightIndex, false, false),
            ('8', "8 (right middle)", Finger.RightMiddle, false, false),
            ('9', "9 (right ring)", Finger.RightRing, false, false),
            ('0', "0 (right pinky)", Finger.RightPinky, false, false),
        },
        new (char, string, Finger, bool, bool)[]
        {
            (';', "semicolon (right index)", Finger.RightIndex, false, false),
            ('\'', "apostrophe (right pinky)", Finger.RightPinky, false, false),
            ('"', "quotation mark (right pinky + Shift)", Finger.RightPinky, true, false),
            ('[', "open bracket (left pinky + Shift)", Finger.LeftPinky, true, false),
            (']', "close bracket (left pinky + Shift)", Finger.LeftPinky, true, false),
            ('-', "hyphen (left pinky + Shift)", Finger.LeftPinky, true, false),
            ('=', "equals (right middle + Shift)", Finger.RightMiddle, true, false),
        },
    };

    private static readonly string[] RegionNames =
    {
        "First Pawprints", "Home Clearing", "Upper Forest", "Lower Trails",
        "Word Woodland", "Capital Peaks", "Number Ridge", "Symbol Summit",
    };

    private static readonly string[] Texts =
    {
        "f j f j j f f j f j j f f j f j f j",
        "d f k j d k f j j f d k f j d k f j",
        "s f l j d k s l l s d f k j s l d k",
        "a f s d j k l a a s d f j a s l d k",
        "g f h j d k s l g h h g f j d k s l a",
        "e f j i d k s l e i i e f j d k s l",
        "r f e u i d k s l r u e i d k s l f",
        "t f e y u i d k s l t y e u i d k s",
        "q w e r t y u i o p a s d f g h j k l",
        "c f s a d k , l c f s a d k , l c f s",
        "v m c f s a d g h j , v m c f s a d",
        "b n v m , c f a s d b n v m , c f a",
        "z x . / b n v m c a , z x . b n v m",
        "the wolf sees a red fox by the pond",
        "Wolf Trails wind through the winter woods.",
        "1 2 3 4 5 6 7 8 9 0 5 4 3 2 1 0 9 8 7 6",
        "wolf ; fox , hare owl berry [ log ] path = den",
        "the quick brown fox jumps over the lazy dog.",
        "Five foxes fed by the old log. Ten owls saw it.",
        "Hazel the hare waved. Tilly the owl told a tale.",
    };

    public static IReadOnlyList<Lesson> All { get; } = Build();

    private static IReadOnlyList<Lesson> Build()
    {
        var lessons = new List<Lesson>();
        int id = 1;
        for (int region = 0; region < RegionNames.Length; region++)
        {
            for (int lesson = 0; lesson < 5; lesson++)
            {
                int keySetIndex = region * 5 + lesson;
                var newKeys = new List<KeySpec>();
                if (keySetIndex < KeySets.Length)
                {
                    newKeys.AddRange(KeySets[keySetIndex].Select(k => new KeySpec(k.c.ToString(), k.d, k.f, k.shifted, k.caps)));
                }
                string? textEntry = keySetIndex < (Texts?.Length ?? 0) ? Texts?[keySetIndex] : null;
                string text = textEntry ?? "wolf forest trail forest wolf trail forest";
                lessons.Add(new Lesson(
                    Id: id++,
                    Region: RegionNames[region],
                    Title: region < 4
                        ? (newKeys.Any() ? $"Learn {string.Join(" and ", newKeys.Select(k => k.Display))}" : $"Practice {id}")
                        : region == 4 ? $"Woodland Words {id}" : region == 5 ? $"Capital Peaks {id}" : region == 6 ? $"Number Ridge {id}" : $"Symbol Summit {id}",
                    Story: "The wolf trots a little farther into the forest.",
                    Instruction: "Type exactly what you see. Watch the glowing key and the suggested finger.",
                    Text: text,
                    NewKeys: newKeys));
            }
        }
        return lessons;
    }

    public static string ResolveText(Lesson lesson, long attempt)
    {
        if (attempt <= 0)
            return lesson.Text;
        return Core.Curriculum.LessonTextGenerator.Generate(lesson, attempt);
    }
}
