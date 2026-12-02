using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using WolfTrails.Core;
using WolfTrails.Core.Progress;
namespace WolfTrails.App.Views;
public sealed class MapView : UserControl
{
    private readonly ChildProgress _progress;
    private readonly Action<Lesson, long> _startLesson;
    private MainWindow? _shell;
    private string _testQuestLevel = "1";
    private bool RegionAvailable(string region) => _progress.IsTestProfile || CurriculumData.All
        .Where(l => l.Region == region).All(l => _progress.CompletedLessons.TryGetValue(l.Id, out var r) && r.Accuracy >= .9);
    private bool FinaleAvailable => _progress.IsTestProfile || CurriculumData.All
        .All(l => _progress.CompletedLessons.TryGetValue(l.Id, out var r) && r.Accuracy >= .9);
    // Design-space size of the world map (scaled by a Viewbox to fit any window)
    private const double MapW = 1180;
    private const double MapH = 650;
    private static readonly (string Name, string Sub, byte R, byte G, byte B)[] Regions =
    {
        ("First Pawprints", "Home row beginnings", 0x7A, 0xB8, 0x7A),
        ("Home Clearing", "The full home row", 0x5E, 0xA8, 0x6E),
        ("Upper Forest", "Reach up higher", 0x4E, 0x8E, 0x9A),
        ("Lower Trails", "Reach down low", 0x9A, 0x8E, 0x5E),
        ("Word Woodland", "Real words appear", 0xC0, 0x8A, 0x5E),
        ("Capital Peaks", "Shift and capitals", 0x7E, 0x6E, 0xB0),
        ("Number Ridge", "The number row", 0xB0, 0x6E, 0x6E),
        ("Symbol Summit", "Every key, all symbols", 0xC0, 0x5E, 0x8A),
    };
    private static readonly (double X, double Y)[] RegionCenters =
    {
        (145, 155), (435, 155), (725, 155), (1015, 155),
        (1015, 445), (725, 445), (435, 445), (145, 445)
    };
    public MapView(MainWindow shell, ChildProgress progress, Action<Lesson, long> startLesson)
    {
        _shell = shell;
        _progress = progress;
        _startLesson = startLesson;
        _startQuestDirect = (region, level, cfg, theme) =>
        {
            var view = new QuestView(_progress, region, level, cfg, theme);
            ShowQuest(view);
        };
        BuildLayout();
    }
    private void BuildLayout()
    {
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var top = new StackPanel();
        top.Children.Add(new TextBlock { Text = $"{_progress.Name}’s World Map", FontSize = 24, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        var btns = new WrapPanel();
        var next = CurriculumData.All.FirstOrDefault(l => IsUnlocked(l) && !_progress.CompletedLessons.ContainsKey(l.Id));
        if (next.Id == 0) next = CurriculumData.All[0];
        btns.Children.Add(MakeButton($"Start lesson {next.Id}", 140, (_, _) => StartLesson(next, 0)));
        btns.Children.Add(MakeButton("Free Practice", 125, OnPractice));
        btns.Children.Add(MakeButton("Quests", 85, OnQuests));
        btns.Children.Add(MakeButton("My Progress", 115, OnProgress));
        btns.Children.Add(MakeButton("Settings", 95, OnSettings));
        btns.Children.Add(MakeButton("Switch player", 115, (_, _) => _shell?.ShowProfiles()));
        top.Children.Add(btns);
        if (_progress.IsTestProfile) top.Children.Add(BuildTestTools());
        Grid.SetRow(top, 0);
        root.Children.Add(top);
        var canvas = new Canvas { Width = MapW, Height = MapH, ClipToBounds = true };
        var vb = new Viewbox { Stretch = Stretch.Uniform, Child = canvas, Margin = new Thickness(0, 8, 0, 0) };
        Grid.SetRow(vb, 1);
        root.Children.Add(vb);
        DrawTerrain(canvas);
        DrawTrail(canvas);
        DrawStartAndGoal(canvas);
        DrawDecorations(canvas);
        DrawRegionNodes(canvas);
        int current = Math.Min(7, CurriculumData.All.TakeWhile(l => _progress.CompletedLessons.TryGetValue(l.Id, out var r) && r.Accuracy >= .9).Count() / 5);
        var wolf = new WolfSprite(85);
        Canvas.SetLeft(wolf, RegionCenters[current].X - 42); Canvas.SetTop(wolf, RegionCenters[current].Y - 64);
        canvas.Children.Add(wolf);
        Content = root;
    }
    public void ShowQuest(QuestView quest)
    {
        Content = quest;
        quest.RequestedMap += (s, e2) => { if (_shell is not null) _shell.ShowMap(); };
    }
    private void DrawTerrain(Canvas canvas)
    {
        // Soft vertical forest gradient
        var bg = new Rectangle { Width = MapW, Height = MapH };
        bg.Fill = new LinearGradientBrush(
            Color.FromRgb(0xE7, 0xF1, 0xDE), Color.FromRgb(0xD5, 0xE7, 0xC8), 90);
        canvas.Children.Add(bg);
        // Light patches (meadows)
        for (int i = 0; i < 7; i++)
        {
            double x = 120 + (i * 173) % 900;
            double y = 180 + (i * 211) % 1200;
            var p = new Ellipse { Width = 220 + i * 20, Height = 90 + i * 10, Fill = new SolidColorBrush(Color.FromArgb(0x40, 0xF2, 0xF8, 0xE2)) };
            Canvas.SetLeft(p, x); Canvas.SetTop(p, y);
            canvas.Children.Add(p);
        }
        // Ponds
        var ponds = new (double X, double Y, double W, double H)[]
        {
            (90, 840, 150, 70), (950, 1140, 170, 80), (820, 500, 130, 60), (200, 520, 120, 55), (930, 200, 140, 65)
        };
        foreach (var p in ponds)
        {
            var e = new Ellipse { Width = p.W, Height = p.H, Fill = new SolidColorBrush(Color.FromRgb(0x9E, 0xC8, 0xD8)) };
            Canvas.SetLeft(e, p.X); Canvas.SetTop(e, p.Y);
            canvas.Children.Add(e);
            var shine = new Ellipse { Width = p.W * 0.6, Height = p.H * 0.4, Fill = new SolidColorBrush(Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF)) };
            Canvas.SetLeft(shine, p.X + p.W * 0.2); Canvas.SetTop(shine, p.Y + p.H * 0.18);
            canvas.Children.Add(shine);
        }
        // Mountain silhouettes near top (Number Ridge / Symbol Summit)
        var m1 = new Polygon { Points = new PointCollection(new[] { new Point(120, 260), new Point(240, 120), new Point(360, 260) }), Fill = new SolidColorBrush(Color.FromArgb(0x50, 0x8A, 0x9A, 0xB0)) };
        var m2 = new Polygon { Points = new PointCollection(new[] { new Point(240, 270), new Point(380, 90), new Point(520, 270) }), Fill = new SolidColorBrush(Color.FromArgb(0x60, 0x7E, 0x8E, 0xA8)) };
        var m3 = new Polygon { Points = new PointCollection(new[] { new Point(760, 250), new Point(900, 110), new Point(1040, 250) }), Fill = new SolidColorBrush(Color.FromArgb(0x50, 0x8A, 0x9A, 0xB0)) };
        canvas.Children.Add(m1); canvas.Children.Add(m2); canvas.Children.Add(m3);
        // snow caps
        var sc = new Polygon { Points = new PointCollection(new[] { new Point(340, 142), new Point(380, 90), new Point(420, 142), new Point(380, 150) }), Fill = new SolidColorBrush(Color.FromArgb(0x90, 0xFF, 0xFF, 0xFF)) };
        canvas.Children.Add(sc);
    }
    private void DrawTrail(Canvas canvas)
    {
        // Winding dashed path through region centers (bottom-left to top)
        var path = new Path
        {
            Stroke = new SolidColorBrush(Color.FromRgb(0xC8, 0xA8, 0x6E)),
            StrokeThickness = 10,
            StrokeDashArray = new DoubleCollection { 14, 10 },
            StrokeLineJoin = PenLineJoin.Round,
            Opacity = 0.8
        };
        var fig = new PathFigure { StartPoint = new Point(30, 65), IsClosed = false };
        for (int i = 0; i < RegionCenters.Length; i++)
        {
            var p = RegionCenters[i];
            Point control = new Point(p.X + 120, p.Y + 160);
            if (i == 0)
            {
                fig.Segments.Add(new LineSegment(new Point(p.X, p.Y), true));
            }
            else
            {
                var prev = RegionCenters[i - 1];
                control = new Point((prev.X + p.X) / 2 + 90, (prev.Y + p.Y) / 2);
                fig.Segments.Add(new QuadraticBezierSegment(control, new Point(p.X, p.Y), true));
            }
        }
        path.Data = new PathGeometry { Figures = { fig } };
        canvas.Children.Add(path);
        // Footprints along the trail
        for (int i = 1; i < RegionCenters.Length; i++)
        {
            var a = RegionCenters[i - 1];
            var b = RegionCenters[i];
            for (int t = 1; t < 4; t++)
            {
                double x = a.X + (b.X - a.X) * t / 4.0;
                double y = a.Y + (b.Y - a.Y) * t / 4.0;
                var fp = new Ellipse { Width = 7, Height = 9, Fill = new SolidColorBrush(Color.FromArgb(0x70, 0x8A, 0x72, 0x48)) };
                Canvas.SetLeft(fp, x + (t % 2 == 0 ? -14 : 14));
                Canvas.SetTop(fp, y + (t % 2 == 0 ? 8 : -8));
                canvas.Children.Add(fp);
            }
        }
    }
    private void DrawStartAndGoal(Canvas canvas)
    {
        // Start marker (bottom-left): a small den sign
        var start = new Border
        {
            Width = 110, Height = 34, CornerRadius = new CornerRadius(12),
            Background = new SolidColorBrush(Color.FromRgb(0x6E, 0x9A, 0x5E)),
            Child = new TextBlock { Text = "TRAILHEAD", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        Canvas.SetLeft(start, 15); Canvas.SetTop(start, 6);
        canvas.Children.Add(start);
        // Goal flag (top, above Symbol Summit)
        var pole = new Rectangle { Width = 5, Height = 60, Fill = new SolidColorBrush(Color.FromRgb(0x6E, 0x5A, 0x40)) };
        Canvas.SetLeft(pole, 145); Canvas.SetTop(pole, 555);
        canvas.Children.Add(pole);
        var flag = new Polygon
        {
            Points = new PointCollection(new[] { new Point(150, 557), new Point(210, 571), new Point(150, 585) }),
            Fill = new SolidColorBrush(Color.FromRgb(0xE0, 0x7A, 0x5E))
        };
        canvas.Children.Add(flag);
        var goalTxt = new TextBlock { Text = "GOAL", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x4B, 0x2E)) };
        Canvas.SetLeft(goalTxt, 162); Canvas.SetTop(goalTxt, 615);
        canvas.Children.Add(goalTxt);
    }
    private void DrawDecorations(Canvas canvas)
    {
        var rnd = new Random(42);
        // Trees
        for (int i = 0; i < 26; i++)
        {
            double x = rnd.NextDouble() * (MapW - 80) + 20;
            double y = rnd.NextDouble() * (MapH - 200) + 60;
            bool snow = y < 420;
            AddTree(canvas, x, y, 0.8 + rnd.NextDouble() * 0.7, snow);
        }
        // Flowers near start and middle
        for (int i = 0; i < 30; i++)
        {
            double x = rnd.NextDouble() * MapW;
            double y = rnd.NextDouble() * MapH;
            var c = (i % 3) switch { 0 => Color.FromRgb(0xE0, 0x8A, 0xB0), 1 => Color.FromRgb(0xF0, 0xC0, 0x60), _ => Color.FromRgb(0xC8, 0x90, 0xE0) };
            var f = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(c) };
            Canvas.SetLeft(f, x); Canvas.SetTop(f, y);
            canvas.Children.Add(f);
        }
    }
    private static void AddTree(Canvas canvas, double x, double y, double scale, bool snow)
    {
        var trunk = new Rectangle { Width = 6 * scale, Height = 14 * scale, Fill = new SolidColorBrush(Color.FromRgb(0x8A, 0x6A, 0x44)) };
        Canvas.SetLeft(trunk, x - 3 * scale); Canvas.SetTop(trunk, y + 12 * scale);
        canvas.Children.Add(trunk);
        var c1 = new Polygon
        {
            Points = new PointCollection(new[] { new Point(x, y - 26 * scale), new Point(x - 15 * scale, y + 14 * scale), new Point(x + 15 * scale, y + 14 * scale) }),
            Fill = new SolidColorBrush(snow ? Color.FromRgb(0x6E, 0x9E, 0x8E) : Color.FromRgb(0x4E, 0x7E, 0x4E))
        };
        var c2 = new Polygon
        {
            Points = new PointCollection(new[] { new Point(x, y - 14 * scale), new Point(x - 12 * scale, y + 22 * scale), new Point(x + 12 * scale, y + 22 * scale) }),
            Fill = new SolidColorBrush(snow ? Color.FromRgb(0x8E, 0xBE, 0xA8) : Color.FromRgb(0x5E, 0x8E, 0x5E))
        };
        canvas.Children.Add(c1);
        canvas.Children.Add(c2);
        if (snow)
        {
            for (int i = 0; i < 4; i++)
            {
                var s = new Ellipse { Width = 4, Height = 4, Fill = Brushes.White };
                Canvas.SetLeft(s, x - 10 * scale + ((i * 7) % 20) * scale);
                Canvas.SetTop(s, y - 18 * scale + ((i * 5) % 28) * scale);
                canvas.Children.Add(s);
            }
        }
    }
    private void DrawRegionNodes(Canvas canvas)
    {
        var all = CurriculumData.All;
        for (int i = 0; i < 8; i++)
        {
            var center = RegionCenters[i];
            var region = Regions[i];
            var lessons = all.Where(l => l.Region == region.Name).OrderBy(l => l.Id).ToList();
            bool anyDone = lessons.Any(l => _progress.CompletedLessons.TryGetValue(l.Id, out var r) && r.Accuracy >= 0.9);
            bool allDone = lessons.Count > 0 && lessons.All(l => _progress.CompletedLessons.TryGetValue(l.Id, out var r) && r.Accuracy >= 0.9);
            // Territory blob
            var blob = new Ellipse
            {
                Width = 275, Height = 260,
                Fill = new SolidColorBrush(Color.FromArgb(allDone ? (byte)0x58 : (byte)0x38, region.R, region.G, region.B))
            };
            Canvas.SetLeft(blob, center.X - 137.5); Canvas.SetTop(blob, center.Y - 130);
            canvas.Children.Add(blob);
            // Region plaque (top of territory)
            var plaque = new Border
            {
                Width = 268, Height = 40, CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(Color.FromArgb(0xE8, 0xFF, 0xFF, 0xF5)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0xB0, region.R, region.G, region.B)),
                BorderThickness = new Thickness(1.5),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var pstack = new StackPanel();
            pstack.Children.Add(new TextBlock
            {
                Text = $"{i + 1}. {region.Name}",
                FontSize = 15, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x2E, 0x4A, 0x3B)),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            pstack.Children.Add(new TextBlock
            {
                Text = region.Sub + (allDone ? "  —  badge earned!" : anyDone ? "  —  in progress" : ""),
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x5A, 0x7A, 0x63)),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            plaque.Child = pstack;
            Canvas.SetLeft(plaque, center.X - 134); Canvas.SetTop(plaque, center.Y - 122);
            canvas.Children.Add(plaque);
            // Lesson nodes: 5 per region arranged in a small arc
            for (int li = 0; li < lessons.Count; li++)
            {
                var lesson = lessons[li];
                double nx = center.X - 127 + li * 52;
                double ny = center.Y + 20 + (li % 2 == 0 ? 0 : 26);
                var node = BuildLessonNode(lesson, i);
                Canvas.SetLeft(node, nx); Canvas.SetTop(node, ny);
                canvas.Children.Add(node);
            }
            // Quest badge + challenge button at the bottom of the territory
            double qx = center.X - 102;
            double qy = center.Y + 96;
            canvas.Children.Add(MakeQuestButton(region.Name, i, "Quest", qx, qy));
            canvas.Children.Add(MakeChallengeButton(region.Name, i, "Challenge", qx + 105, qy));
            // After Symbol Summit: full typing challenge
            if (region.Name == "Symbol Summit")
            {
                canvas.Children.Add(MakeQuestButton(region.Name, i, "Grand Finale", center.X - 65, qy + 45, grand: true));
            }
        }
    }
    private Border BuildLessonNode(Lesson lesson, int regionIndex)
    {
        bool unlocked = IsUnlocked(lesson);
        bool done = _progress.CompletedLessons.TryGetValue(lesson.Id, out var r) && r.Accuracy >= 0.9;
        string status = done ? "done" : unlocked ? "play" : "locked";
        var brush = done
            ? Color.FromRgb(0xE9, 0xF3, 0xDC)
            : unlocked ? Color.FromRgb(0xFF, 0xFF, 0xFF) : Color.FromRgb(0xE4, 0xE9, 0xE0);
        var node = new Border
        {
            Width = 46, Height = 56,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(brush),
            BorderBrush = new SolidColorBrush(done ? Color.FromRgb(0x8A, 0xA8, 0x5E) : unlocked ? Color.FromRgb(0x9D, 0xB8, 0xA5) : Color.FromRgb(0xC8, 0xD0, 0xC4)),
            BorderThickness = new Thickness(done ? 2 : 1),
            Cursor = unlocked ? Cursors.Hand : Cursors.Arrow
        };
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text = done ? "Badge" : unlocked ? "Play" : "Lock",
            FontSize = 12, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(done ? Color.FromRgb(0x6E, 0x8A, 0x3E) : Color.FromRgb(0x3A, 0x4A, 0x40)),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        sp.Children.Add(new TextBlock
        {
            Text = $"#{lesson.Id}",
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(0x5A, 0x7A, 0x63)),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        node.Child = sp;
        node.ToolTip = unlocked
            ? $"Lesson {lesson.Id} — {lesson.Title}"
            : $"Finish lesson {lesson.Id - 1} with 90% accuracy to unlock.";
        if (unlocked)
        {
            RoutedEventHandler click = (s, e) =>
            {
                long attempt = done ? 1 + (DateTime.Now.Ticks % 1000) : 0;
                StartLesson(lesson, attempt);
            };
            node.MouseLeftButtonUp += (s, me) => click(s, new RoutedEventArgs());
            node.Focusable = true;
            node.KeyDown += (s, e) => { if (e.Key is Key.Enter or Key.Space) { e.Handled = true; click(s, new RoutedEventArgs()); } };
        }
        return node;
    }
private Border MakeQuestButton(string region, int regionIndex, string label, double x, double y, bool grand = false)
    {
        bool enabled = grand ? FinaleAvailable : RegionAvailable(region);
        var b = new Border
        {
            Width = grand ? 130 : 95, Height = 40,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(enabled
                ? (grand ? Color.FromRgb(0xE0, 0x9A, 0x5E) : Color.FromRgb(0x8A, 0xA8, 0xC8))
                : Color.FromRgb(0xE4, 0xE9, 0xE0)),
            BorderBrush = new SolidColorBrush(enabled ? Color.FromRgb(0x6E, 0x5A, 0x3E) : Color.FromRgb(0xC8, 0xD0, 0xC4)),
            BorderThickness = new Thickness(1),
            Cursor = enabled ? Cursors.Hand : Cursors.Arrow
        };
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text = label, FontSize = 13, FontWeight = FontWeights.Bold,
            Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center
        });
        sp.Children.Add(new TextBlock
        {
            Text = _progress.IsTestProfile ? "test access" : enabled ? (grand ? "all trails complete" : "Level 1+") : (grand ? "finish all 40 lessons" : "finish lessons"),
            FontSize = 9.5, Foreground = new SolidColorBrush(Color.FromArgb(0xC8, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        b.Child = sp;
        Canvas.SetLeft(b, x); Canvas.SetTop(b, y);
        b.ToolTip = enabled ? $"Start the {label} for {region}" : grand ? "Complete all 40 lessons with at least 90% accuracy to unlock the Grand Finale." : $"Complete all {region} lessons to unlock.";
        if (enabled)
        {
            RoutedEventHandler click = (s, e) => StartQuest(region, label);
            b.MouseLeftButtonUp += (s, me) => click(s, new RoutedEventArgs());
            b.Focusable = true;
            b.KeyDown += (s, e) => { if (e.Key is Key.Enter or Key.Space) { e.Handled = true; click(s, new RoutedEventArgs()); } };
        }
        return b;
    }
    private Border MakeChallengeButton(string region, int regionIndex, string label, double x, double y)
    {
        bool regionDone = RegionAvailable(region);
        var b = new Border
        {
            Width = 95, Height = 40,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(regionDone ? Color.FromRgb(0xC8, 0x8A, 0xB0) : Color.FromRgb(0xE4, 0xE9, 0xE0)),
            BorderBrush = new SolidColorBrush(regionDone ? Color.FromRgb(0x8A, 0x4B, 0x78) : Color.FromRgb(0xC8, 0xD0, 0xC4)),
            BorderThickness = new Thickness(1),
            Cursor = regionDone ? Cursors.Hand : Cursors.Arrow
        };
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text = "Challenge", FontSize = 12, FontWeight = FontWeights.Bold,
            Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center
        });
        sp.Children.Add(new TextBlock
        {
            Text = regionDone ? "typing test" : "finish lessons",
            FontSize = 9.5, Foreground = new SolidColorBrush(Color.FromArgb(0xC8, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        b.Child = sp;
        Canvas.SetLeft(b, x); Canvas.SetTop(b, y);
        b.ToolTip = regionDone ? "A timed typing challenge using keys from this region" : $"Complete all {region} lessons to unlock.";
        if (regionDone)
        {
            RoutedEventHandler click = (s, e) => StartChallenge(region);
            b.MouseLeftButtonUp += (s, me) => click(s, new RoutedEventArgs());
            b.Focusable = true;
            b.KeyDown += (s, e) => { if (e.Key is Key.Enter or Key.Space) { e.Handled = true; click(s, new RoutedEventArgs()); } };
        }
        return b;
    }
    private void StartQuest(string region, string label)
    {
        int level = _progress.QuestBest.Where(kv => kv.Key.region == region).Select(kv => kv.Key.level).DefaultIfEmpty(0).Max() + 1;
        if (_progress.IsTestProfile && label != "Grand Finale" && (!int.TryParse(_testQuestLevel, out level) || level is < 1 or > 999))
        {
            _shell?.UpdateStatus("Choose an ADMIN quest level from 1 to 999.");
            return;
        }
        if (label == "Grand Finale")
        {
            if (!FinaleAvailable)
            {
                _shell?.UpdateStatus("Complete all 40 lessons with at least 90% accuracy to unlock the Grand Finale.");
                return;
            }
            long attempt = DateTime.Now.Ticks;
            string text = "The wolf is home! Pack 29 gems + 46 stars = 75. " +
                "Quick foxes jump by the den; howl: \"We did it!\" " +
                "@#$%^&*()_+{}[]|\\:;'<>,.?/~`-= 0123456789";
            var finale = CurriculumData.All.Last() with { Title = "Grand Finale", Story = "Every trail leads home.", Instruction = "A full US QWERTY challenge. Take your time and use the opposite-hand Shift key.", Text = text };
            _startLesson(finale, attempt);
            return;
        }
        if (!RegionAvailable(region))
        {
            _shell?.UpdateStatus($"Complete all {region} lessons with 90% accuracy to unlock its quest.");
            return;
        }
        var questCfg = BuildQuestConfig(region);
        StartQuestDirect(region, level, questCfg, ThemeFor(region));
    }
    private void StartChallenge(string region)
    {
        if (!RegionAvailable(region)) return;
        // Timed challenge: a long typing run using region-restricted keys.
        string? restriction = KeysForRegion(region);
        long attempt = 1 + DateTime.Now.Ticks % 1000;
        var lesson = CurriculumData.All.Last(l => l.Region == region);
        string text = string.Join(" ", Enumerable.Range(0, 24)
            .Select(i => QuestTextGenerator.GenerateFor(QuestKind.Rival, attempt + i, restriction)));
        var challengeLesson = lesson with { Text = text };
        _startLesson(challengeLesson, attempt);
    }
    private Action<string, int, QuestConfig, string> _startQuestDirect = null!;
    private void StartQuestDirect(string region, int level, QuestConfig cfg, string theme) => _startQuestDirect(region, level, cfg, theme);
    private static string? KeysForRegion(string region)
    {
        return QuestTextGenerator.KeysForRegion(region);
    }
    private static QuestConfig BuildQuestConfig(string region)
    {
        return region switch
        {
            "First Pawprints" => new QuestConfig
            {
                Title = "The Forest Trek",
                Story = "The wolf treks through the forest, leaping over hunter traps and logs, scaring rival wolves and magical orbs, all the way home to its den.",
                Distance = 1, Obstacles = 4, RivalCount = 1, OrbCount = 1,
            },
            "Home Clearing" => new QuestConfig
            {
                Title = "The Forest Trek",
                Story = "Deeper in the woods the wolf leaps logs, dodges traps, and howls rival wolves away to reach the den.",
                Distance = 1, Obstacles = 5, RivalCount = 1, OrbCount = 1,
            },
            "Upper Forest" => new QuestConfig
            {
                Title = "The Frozen Mountain",
                Story = "The wolf must trek across a snowy mountain to reach a sheltered cave before a blizzard arrives. Dodge falling icicles, leap snowdrifts and cracked ice, howl ice spirits and mountain goats out of the way.",
                Distance = 1.2, Obstacles = 5, RivalCount = 1, OrbCount = 1,
            },
            "Lower Trails" => new QuestConfig
            {
                Title = "The Forest Trek",
                Story = "The wolf races along the lower trails, leaping over logs and traps while scaring off rivals and orbs.",
                Distance = 1, Obstacles = 5, RivalCount = 1, OrbCount = 1,
            },
            "Word Woodland" => new QuestConfig
            {
                Title = "The Desert Crossing",
                Story = "The wolf crosses a vast desert to find a hidden oasis. Scare scorpions and jackals, dodge cacti, howl sandstorms away, and leap rolling tumbleweeds.",
                Distance = 1.3, Obstacles = 5, RivalCount = 2, OrbCount = 1,
            },
            "Capital Peaks" => new QuestConfig
            {
                Title = "The Frozen Mountain",
                Story = "Higher than ever, the wolf crosses the frozen peaks. Dodge icicles, leap snowdrifts, howl ice spirits and mountain goats away, and reach the cave before the blizzard.",
                Distance = 1.3, Obstacles = 6, RivalCount = 1, OrbCount = 1,
            },
            "Number Ridge" => new QuestConfig
            {
                Title = "The Forgotten Kingdom",
                Story = "The wolf navigates the ruins of an ancient kingdom to recover a magical moonstone. Shatter stone guardians, leap collapsed pillars, scare ghostly knights, dissolve barriers, dodge falling stones.",
                Distance = 1.3, Obstacles = 6, RivalCount = 2, OrbCount = 1,
            },
            "Symbol Summit" => new QuestConfig
            {
                Title = "The Forgotten Kingdom",
                Story = "At the summit the wolf faces the final ruins: stone guardians, ghostly knights and falling stones guard the moonstone. Absorb its power and the trail home opens.",
                Distance = 1.4, Obstacles = 6, RivalCount = 2, OrbCount = 2,
            },
            _ => new QuestConfig { Title = "The Forest Trek", Story = "The wolf treks home.", Distance = 1, Obstacles = 4 }
        };
    }
    private static string ThemeFor(string region) => region switch
    {
        "Upper Forest" or "Capital Peaks" => "frozen",
        "Word Woodland" => "desert",
        "Number Ridge" or "Symbol Summit" => "ruins",
        _ => "forest"
    };
    private void StartLesson(Lesson lesson, long attempt)
    {
        if (!IsUnlocked(lesson)) return;
        string text = CurriculumData.ResolveText(lesson, attempt);
        var toStart = attempt == 0 ? lesson : lesson with { Text = text };
        _startLesson(toStart, attempt);
    }
    private bool IsUnlocked(Lesson lesson)
    {
        if (_progress.IsTestProfile) return true;
        if (lesson.Id == 1)
            return true;
        var previous = CurriculumData.All.FirstOrDefault(l => l.Id == lesson.Id - 1);
        if (previous.Id == 0)
            return true;
        return _progress.CompletedLessons.TryGetValue(previous.Id, out var result) && result.Accuracy >= 0.9;
    }
    private Button MakeButton(string text, double width, RoutedEventHandler handler)
    {
        var b = new Button { Content = text, Width = width, MinHeight = 38, Padding = new Thickness(6), Margin = new Thickness(0, 0, 6, 6) };
        b.Click += handler;
        return b;
    }
    private void OnPractice(object sender, RoutedEventArgs e)
    {
        Content = new FreePracticeView(() => _shell?.ShowMap(), () =>
        {
            long attempt = DateTime.Now.Ticks;
            var lesson = CurriculumData.All.Last();
            string text = QuestTextGenerator.GenerateSentence(attempt, 12) + " " +
                string.Join(" ", Enumerable.Range(0, 18).Select(i => QuestTextGenerator.GenerateFor(QuestKind.Rival, attempt + i)));
            _startLesson(lesson with { Title = "Full keyboard practice", Story = "Every key is welcome on this trail.", Instruction = "Type the words and symbols. There is no speed requirement.", Text = text }, attempt);
        });
    }
    private void OnQuests(object sender, RoutedEventArgs e)
    {
        var root = new DockPanel { Margin = new Thickness(24) };
        var back = new Button { Content = "Back to World Map", Height = 40, Margin = new Thickness(0, 0, 0, 16) };
        back.Click += (_, _) => _shell?.ShowMap();
        DockPanel.SetDock(back, Dock.Top); root.Children.Add(back);
        if (_progress.IsTestProfile)
        {
            var tools = BuildTestTools(); DockPanel.SetDock(tools, Dock.Top); root.Children.Add(tools);
        }
        var cards = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        foreach (var region in Regions)
        {
            var config = BuildQuestConfig(region.Name);
            var card = new Button { IsEnabled = RegionAvailable(region.Name), Margin = new Thickness(8), Padding = new Thickness(16), Background = new SolidColorBrush(Color.FromRgb(region.R, region.G, region.B)) };
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = config.Title, FontSize = 21, FontWeight = FontWeights.Bold });
            text.Children.Add(new TextBlock { Text = region.Name, FontSize = 16, Margin = new Thickness(0, 8, 0, 0) });
            if (!card.IsEnabled) text.Children.Add(new TextBlock { Text = "Finish this region’s lessons to unlock", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
            card.Content = text;
            card.Click += (_, _) => StartQuest(region.Name, "Quest");
            cards.Children.Add(card);
        }
        root.Children.Add(cards); Content = root;
    }
    private Border BuildTestTools()
    {
        var panel = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(new TextBlock { Text = "ADMIN TEST MODE — All lessons, quests and Grand Finale unlocked.  ", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = "Quest level: ", VerticalAlignment = VerticalAlignment.Center });
        var level = new ComboBox { IsEditable = true, Width = 75, Text = _testQuestLevel, Margin = new Thickness(0, 0, 10, 0) };
        for (int i = 1; i <= 10; i++) level.Items.Add(i.ToString());
        System.Windows.Automation.AutomationProperties.SetName(level, "ADMIN quest test level (1 to 999)");
        level.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler((_, e) => _testQuestLevel = e.OriginalSource is TextBox box ? box.Text : level.Text));
        panel.Children.Add(level);
        panel.Children.Add(new TextBlock { Text = "Select 1–10 or type 1–999. Test scores stay in this profile.", VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        return new Border { Child = panel, Padding = new Thickness(10), Margin = new Thickness(0, 4, 0, 6), Background = Brushes.LightGoldenrodYellow, CornerRadius = new CornerRadius(8) };
    }
    private void OnProgress(object sender, RoutedEventArgs e)
    {
        var dialog = new ProgressWindow(_progress);
        dialog.ShowDialog();
    }
    private void OnSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_progress);
        dialog.Owner = _shell;
        dialog.ShowDialog();
        _shell?.ShowMap();
    }
}
