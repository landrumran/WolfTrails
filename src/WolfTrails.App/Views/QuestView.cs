using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using WolfTrails.Core;
using WolfTrails.Core.Progress;

namespace WolfTrails.App.Views;

public sealed class QuestResult
{
    public bool Won { get; init; }
    public int Points { get; init; }
    public double Accuracy { get; init; } = 1;
    public int Correct { get; init; }
    public int Attempts { get; init; }
    public double Wpm { get; init; }
    public int BestCombo { get; init; }
    public int RivalsScared { get; init; }
    public int OrbsScared { get; init; }
    public int ObstaclesDodged { get; init; }
}

public sealed class RivalWolf
{
    public required WolfSprite Sprite { get; init; }
    public required TextBlock Bubble { get; init; }
    public required Border BubbleBorder { get; init; }
    public double X { get; set; }
    public string Prompt { get; set; } = "";
    public int Pos { get; set; }
    public double Speed { get; set; }
    public int Points { get; init; }
    public bool Leaving { get; set; }
}

public sealed class Orb
{
    public required string Prompt { get; init; }
    public required UIElement Element { get; init; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Phase { get; set; }
    public int Points { get; init; }
    public bool Leaving { get; set; }
}

public sealed class Obstacle
{
    public required UIElement Element { get; init; }
    public double X { get; set; }
    public double Size { get; set; }
    public QuestKind Kind { get; set; }
    public bool Passed { get; set; }
    public string Name { get; init; } = "";
    public string Prompt { get; init; } = "";
    public Border Bubble { get; init; } = null!;
}

public sealed class GroundDecor
{
    public required UIElement Element { get; init; }
    public double X { get; set; }
}

public sealed class QuestView : UserControl
{
    private const double W = 1100;
    private const double H = 440;
    private const double GroundY = 330;
    private const double StartX = 120;
    private const double FinishX = 920;
    private const double SpawnX = 1030;
    private const double EncounterX = StartX + 110;

    private readonly ChildProgress _progress;
    private readonly string _region;
    private readonly int _level;
    private readonly QuestConfig _config;
    private readonly string _theme;
    private Canvas _canvas = null!;
    private WolfSprite _wolf = null!;
    private TextBlock _bubbleText = null!;
    private TextBlock _encounterName = null!;
    private Border _bubble = null!;
    private TextBlock _scoreText = null!;
    private TextBlock _accText = null!;
    private TextBlock _wpmText = null!;
    private TextBlock _comboText = null!;
    private TextBlock _hintText = null!;
    private TextBlock _distanceText = null!;
    private TextBlock _keyFeedback = null!;
    private TextBlock _approachText = null!;
    private EncounterApproach _approach = null!;
    private double _targetScreenX = SpawnX;
    private double _sceneOffset;
    private readonly List<Canvas> _sceneTiles = new();
    private readonly List<GroundDecor> _groundDecor = new();
    private Canvas _destination = null!;
    private UIElement? _activeEntity;
    private int _closeCalls;
    private double _orbPhase;
    private readonly List<MagicOrbSprite> _magicOrbs = new();
    private DispatcherTimer? _feedbackTimer;
    private DispatcherTimer _timer = null!;
    private readonly Random _rng;
    private readonly bool _reduced;

    private string _prompt = "";
    private int _pos;
    private int _correct;
    private int _attempts;
    private double _wolfX;
    private int _requiredCharacters;
    private bool _homeStretch;
    private bool _walking;
    private int PromptLength => 14 + Math.Clamp(_level - 1, 0, 6) * 2;
    private const int HomeStretchLength = 18;
    private double _jumpT = -1;
    private bool _finished;
    private bool _paused;
    private int _points;
    private int _dodged;
    private double _activeMs;
    private DateTime _lastTick = DateTime.UtcNow;
    private int _combo;
    private int _bestCombo;
    private QuestKind _challengeKind;
    private double _targetX;
    private bool _started;
    private Obstacle? _activeObstacle;
    private long _lastStamp = System.Diagnostics.Stopwatch.GetTimestamp();
    private Window? _owner;
    private bool _suspended;
    private Button _pauseButton = null!;
    private readonly List<RivalWolf> _rivals = new();
    private readonly List<Orb> _orbs = new();
    private readonly List<Obstacle> _obstacles = new();

    public event RoutedEventHandler? RequestedMap;

    public QuestView(ChildProgress progress, string region, int level, QuestConfig config, string theme)
    {
        _progress = progress;
        _region = region;
        _level = level;
        _config = config;
        _theme = theme;
        _reduced = progress.ReducedMotion;
        _rng = new Random(unchecked(region.GetHashCode() * 31 + level));
        _wolfX = StartX;

        Focusable = true;
        BuildVisuals();
        PlaceEntities();
        _requiredCharacters = _obstacles.Sum(o => o.Prompt.Length) + _rivals.Sum(r => r.Prompt.Length)
            + _orbs.Sum(o => o.Prompt.Length) + HomeStretchLength;
        NextChallenge();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _timer.Tick += OnTick;
        _timer.Start();
        PreviewKeyDown += OnQuestKey;
        DataObject.AddPastingHandler(this, (_, e) => e.CancelCommand());
        Unloaded += (_, _) => {
            _timer.Stop(); _feedbackTimer?.Stop();
            if (_owner is not null) { _owner.Activated -= OnActivated; _owner.Deactivated -= OnDeactivated; }
        };
        PreviewTextInput += OnQuestText;
        Loaded += (s, e) => {
            _owner = Window.GetWindow(this);
            if (_owner is not null) { _owner.Activated += OnActivated; _owner.Deactivated += OnDeactivated; }
            _lastStamp = System.Diagnostics.Stopwatch.GetTimestamp();
            Focus();
        };
    }

    private void BuildVisuals()
    {
        var outer = new Grid { Margin = new Thickness(16) };
        outer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        outer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new StackPanel();
        header.Children.Add(new TextBlock
        {
            Text = $"{_config.Title}  —  Level {_level}",
            FontSize = 20, FontWeight = FontWeights.Bold,
            Foreground = Brush(0x2E, 0x4A, 0x3B)
        });
        header.Children.Add(new TextBlock
        {
            Text = _config.Story,
            FontSize = 13, Foreground = Brush(0x5A, 0x7A, 0x63),
            TextWrapping = TextWrapping.Wrap, MaxWidth = 800
        });
        var hud = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        _scoreText = new TextBlock { Text = "Points: 0", FontSize = 15, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 18, 0) };
        _accText = new TextBlock { Text = "Accuracy: 100%", FontSize = 15, Margin = new Thickness(0, 0, 18, 0) };
        _wpmText = new TextBlock { Text = "WPM: 0", FontSize = 15, Margin = new Thickness(0, 0, 18, 0) };
        _comboText = new TextBlock { Text = "", FontSize = 15, FontWeight = FontWeights.Bold, Foreground = Brush(0xB0, 0x8A, 0x2E) };
        _distanceText = new TextBlock { Text = $"Distance: 0 / {(int)(_config.Distance * 100)}", FontSize = 15 };
        _keyFeedback = new TextBlock { FontSize = 18, MinWidth = 100, Margin = new Thickness(12, 0, 0, 0) };
        hud.Children.Add(_keyFeedback);
        hud.Children.Add(_scoreText); hud.Children.Add(_accText); hud.Children.Add(_wpmText); hud.Children.Add(_comboText); hud.Children.Add(_distanceText);
        var sp2 = new StackPanel { Orientation = Orientation.Vertical };
        sp2.Children.Add(header); sp2.Children.Add(hud);
        Grid.SetRow(sp2, 0);
        outer.Children.Add(sp2);

        _canvas = new Canvas { Width = W, Height = H, ClipToBounds = true, Background = Brushes.Transparent };
        var stage = _canvas;
        for (int tile = 0; tile < 2; tile++)
        {
            _canvas = new Canvas { Width = W, Height = H };
            DrawTheme();
            Canvas.SetLeft(_canvas, tile * W);
            stage.Children.Add(_canvas); _sceneTiles.Add(_canvas);
        }
        _canvas = new Canvas { Width = W, Height = H, Visibility = Visibility.Collapsed };
        switch (_theme)
        {
            case "frozen": AddCave(); break;
            case "desert": DrawOasis(); break;
            case "ruins": DrawMoonstone(); break;
            default: AddDen(); break;
        }
        _destination = _canvas;
        _canvas = stage; _canvas.Children.Add(_destination);
        for (int i = 0; i < 16; i++)
        {
            double x = i * 75;
            var stone = AddEllipse(x, GroundY + 18 + (i % 3) * 22, 18, 5, BrushA(95, 105, 120, 90));
            _groundDecor.Add(new GroundDecor { Element = stone, X = x });
        }
        _wolf = new WolfSprite(120);
        Canvas.SetLeft(_wolf, _wolfX); Canvas.SetTop(_wolf, GroundY - 73);
        _canvas.Children.Add(_wolf);
        _wolf.Stop();

        var vb = new Viewbox { Stretch = Stretch.Uniform, Child = _canvas };
        Grid.SetRow(vb, 1);
        outer.Children.Add(vb);

        _bubbleText = new TextBlock
        {
            FontFamily = new FontFamily("Consolas"), FontSize = 26, FontWeight = FontWeights.Bold,
            MaxWidth = 240, TextWrapping = TextWrapping.Wrap,
            Foreground = Brush(0x22, 0x2B, 0x30)
        };
        _encounterName = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Brushes.DarkSlateGray, Margin = new Thickness(0, 0, 0, 5) };
        var challengeCard = new StackPanel();
        challengeCard.Children.Add(_encounterName); challengeCard.Children.Add(_bubbleText);
        _bubble = new Border
        {
            Background = BrushA(0xF0, 0xFF, 0xFF, 0xF0),
            BorderBrush = Brush(0x9D, 0xB8, 0xA5),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 8, 14, 8),
            Child = challengeCard,
            Margin = new Thickness(0, 6, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _canvas.Children.Add(_bubble);
        System.Windows.Controls.Panel.SetZIndex(_bubble, 10);
        _approachText = new TextBlock { FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = Brushes.DarkSlateGray, Text = "Start typing to set off!", MaxWidth = W - 48, TextWrapping = TextWrapping.Wrap };
        Canvas.SetLeft(_approachText, 24); Canvas.SetTop(_approachText, 16);
        _canvas.Children.Add(_approachText);
        Panel.SetZIndex(_approachText, 11);

        var foot = new Grid { Margin = new Thickness(0, 12, 0, 8) };
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _hintText = new TextBlock
        {
            FontSize = 15, TextWrapping = TextWrapping.Wrap, MaxWidth = 760,
            Foreground = Brush(0x8A, 0x4B, 0x0F),
            VerticalAlignment = VerticalAlignment.Center
        };
        _hintText.Margin = new Thickness(0, 0, 16, 0);
        var exit = new Button { Content = "Back to Map", Width = 120, Height = 34, Margin = new Thickness(6, 0, 0, 0) };
        exit.Click += (s, e) => { _timer.Stop(); RequestedMap?.Invoke(this, new RoutedEventArgs()); };
        Grid.SetColumn(exit, 2);
        foot.Children.Add(exit);
        _pauseButton = new Button { Content = "Pause", Width = 90, Height = 34 };
        _pauseButton.Click += (_, _) => { _paused = !_paused; _pauseButton.Content = _paused ? "Resume" : "Pause"; _lastStamp = System.Diagnostics.Stopwatch.GetTimestamp(); if (_paused) { _wolf.Stop(); _walking = false; } else Focus(); };
        Grid.SetColumn(_pauseButton, 1);
        foot.Children.Add(_pauseButton);
        foot.Children.Add(_hintText);
        Grid.SetRow(foot, 2);
        outer.Children.Add(foot);

        Content = outer;
    }

    private static SolidColorBrush Brush(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));
    private static SolidColorBrush BrushA(byte a, byte r, byte g, byte b) => new(Color.FromArgb(a, r, g, b));

    private void DrawTheme()
    {
        switch (_theme)
        {
            case "frozen":
                AddRect(0, 0, W, H, Brush(0xEA, 0xF4, 0xFB));
                AddPoly(new[] { new Point(0, 200), new Point(275, 45), new Point(550, 185), new Point(825, 35), new Point(1100, 175), new Point(1100, 440), new Point(0, 440) }, Brush(0xC4, 0xD8, 0xE8));
                AddPoly(new[] { new Point(0, 240), new Point(330, 90), new Point(605, 220), new Point(880, 80), new Point(1100, 220), new Point(1100, 440), new Point(0, 440) }, Brush(0x9F, 0xBC, 0xD2));
                for (int i = 0; i < 14; i++) AddPine(_rng.NextDouble() * W, 120 + _rng.NextDouble() * 120, 0.8 + _rng.NextDouble() * 0.6, snow: true);
                AddRect(0, GroundY, W, H - GroundY, Brush(0xD9, 0xE8, 0xF2));
                for (int i = 0; i < 30; i++)
                {
                    var s = (Ellipse)AddEllipse(0, 0, 3, 3, BrushA(160, 255, 255, 255));
                    Canvas.SetLeft(s, _rng.NextDouble() * W);
                    Canvas.SetTop(s, _rng.NextDouble() * (GroundY - 20));
                    _flakes.Add(s);
                }
                break;
            case "desert":
                AddRect(0, 0, W, 250, Brush(0xF5, 0xC4, 0x8A));
                AddEllipse(700, 40, 90, 40, BrushA(120, 0xFF, 0xE0, 0xB0));
                AddRect(0, 250, W, H - 250, Brush(0xE8, 0xB0, 0x6E));
                AddPoly(new[] { new Point(0, 240), new Point(220, 130), new Point(385, 220), new Point(550, 125), new Point(770, 230), new Point(935, 155), new Point(1100, 240), new Point(1100, 440), new Point(0, 440) }, Brush(0xD9, 0x9A, 0x5B));
                for (int i = 0; i < 6; i++) AddCactus(150 + _rng.NextDouble() * 800, 300 + _rng.NextDouble() * 30);
                break;
            case "ruins":
                AddRect(0, 0, W, H, Brush(0xDF, 0xE8, 0xDD));
                AddRect(0, GroundY, W, H - GroundY, Brush(0xB8, 0xC4, 0xAD));
                for (int i = 0; i < 5; i++) AddColumn(180 + i * 180, 190 + _rng.Next(70));
                AddRect(140, 250, 320, 16, Brush(0x9C, 0xA8, 0x92));
                AddRect(690, 230, 90, 100, Brush(0x9C, 0xA8, 0x92));
                break;
            default:
                AddRect(0, 0, W, H, Brush(0xE4, 0xEF, 0xDE));
                AddRect(0, GroundY, W, H - GroundY, Brush(0xB5, 0xD0, 0x9C));
                for (int i = 0; i < 12; i++) AddPine(_rng.NextDouble() * W, 140 + _rng.NextDouble() * 140, 0.7 + _rng.NextDouble() * 0.5, snow: false);
                break;
        }
        AddRect(0, GroundY, W, 5, Brush(0x7E, 0x9A, 0x6E));
    }

    private List<UIElement> _flakes = new();

    private void AddDen()
    {
        AddPoly(new[] { new Point(W - 140, GroundY), new Point(W - 60, GroundY), new Point(W - 100, GroundY - 45) }, Brush(0x6E, 0x52, 0x38));
        AddEllipse(W - 124, GroundY - 32, 40, 34, Brush(0x4A, 0x36, 0x24));
    }

    private void AddCave()
    {
        AddPoly(new[] { new Point(W - 140, GroundY), new Point(W - 50, GroundY), new Point(W - 80, GroundY - 55), new Point(W - 115, GroundY - 55) }, Brush(0x8A, 0x9A, 0xAC));
        AddEllipse(W - 118, GroundY - 42, 44, 46, Brush(0x55, 0x66, 0x78));
    }

    private void DrawOasis()
    {
        AddPine(W - 60, GroundY - 80, 1.1, snow: false);
        AddEllipse(W - 190, GroundY - 12, 150, 28, Brush(0x66, 0xC8, 0xE0));
        AddEllipse(W - 175, GroundY - 8, 110, 16, BrushA(160, 255, 255, 255));
    }

    private void DrawMoonstone()
    {
        var glow = AddEllipse(0, 0, 50, 50, BrushA(90, 0xC0, 0xD8, 0xFF));
        Canvas.SetLeft(glow, W - 110); Canvas.SetTop(glow, GroundY - 78);
        var stone = AddEllipse(0, 0, 34, 34, Brush(0x9A, 0xB8, 0xF0));
        Canvas.SetLeft(stone, W - 102); Canvas.SetTop(stone, GroundY - 70);
        var crack = AddEllipse(0, 0, 6, 14, Brush(0xE0, 0xEC, 0xFF));
        Canvas.SetLeft(crack, W - 95); Canvas.SetTop(crack, GroundY - 66);
    }

    private void AddSign(double x, string label)
    {
        AddRect(x, GroundY - 32, 7, 32, Brush(0x8A, 0x6A, 0x44));
        var plate = new Border
        {
            Width = 62, Height = 24, Background = Brush(0xD9, 0xC0, 0x96),
            CornerRadius = new CornerRadius(4), BorderBrush = Brush(0x8A, 0x6A, 0x44), BorderThickness = new Thickness(1),
            Child = new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Brush(0x4A, 0x36, 0x20), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        Canvas.SetLeft(plate, x - 28); Canvas.SetTop(plate, GroundY - 54);
        _canvas.Children.Add(plate);
    }

    private void AddPine(double x, double y, double scale, bool snow)
    {
        AddRect(x - 3 * scale, y + 10 * scale, 6 * scale, 12 * scale, Brush(0x7E, 0x5A, 0x3A));
        AddPoly(new[] { new Point(x, y - 26 * scale), new Point(x - 14 * scale, y + 12 * scale), new Point(x + 14 * scale, y + 12 * scale) }, snow ? Brush(0x6E, 0x9E, 0x8E) : Brush(0x3E, 0x6B, 0x4A));
        AddPoly(new[] { new Point(x, y - 16 * scale), new Point(x - 11 * scale, y + 20 * scale), new Point(x + 11 * scale, y + 20 * scale) }, snow ? Brush(0x8E, 0xBE, 0xA8) : Brush(0x4E, 0x7E, 0x58));
        if (snow)
            for (int i = 0; i < 5; i++)
            {
                var s = AddEllipse(0, 0, 3.4, 3.4, Brush(255, 255, 255));
                Canvas.SetLeft(s, x - 10 * scale + _rng.NextDouble() * 20 * scale);
                Canvas.SetTop(s, y - 20 * scale + _rng.NextDouble() * 30 * scale);
            }
    }

    private void AddCactus(double x, double y)
    {
        AddRect(x, y - 42, 13, 46, Brush(0x5E, 0x8E, 0x4A));
        AddRect(x - 13, y - 30, 13, 9, Brush(0x5E, 0x8E, 0x4A));
        AddRect(x - 13, y - 45, 9, 18, Brush(0x5E, 0x8E, 0x4A));
    }

    private void AddColumn(double x, double h)
    {
        AddRect(x, GroundY - h, 18, h, Brush(0xA8, 0xB2, 0x9C));
        AddRect(x - 4, GroundY - h - 8, 26, 8, Brush(0xB8, 0xC0, 0xAA));
    }

    private UIElement AddRect(double x, double y, double w, double h, Brush b)
    {
        var r = new Rectangle { Width = w, Height = h, Fill = b };
        Canvas.SetLeft(r, x); Canvas.SetTop(r, y);
        _canvas.Children.Add(r);
        return r;
    }

    private UIElement AddPoly(Point[] pts, Brush b)
    {
        var g = new Polygon { Points = new PointCollection(pts), Fill = b };
        _canvas.Children.Add(g);
        return g;
    }

    private UIElement AddEllipse(double x, double y, double w, double h, Brush b)
    {
        var e = new Ellipse { Width = w, Height = h, Fill = b };
        Canvas.SetLeft(e, x); Canvas.SetTop(e, y);
        _canvas.Children.Add(e);
        return e;
    }

    private void PlaceEntities()
    {
        var encounterNames = _theme switch
        {
            "frozen" => new[] { "Falling icicles", "Snowdrift", "Ice spirit", "Mountain goat", "Cracked ice" },
            "desert" => new[] { "Scorpion", "Cactus", "Sandstorm", "Tumbleweed", "Desert jackal" },
            "ruins" => new[] { "Stone guardian", "Collapsed pillar", "Ghostly knight", "Magical barrier", "Falling stones" },
            _ => new[] { "Fallen log", "Hunter trap", "Magical orb", "Fallen log", "Hunter trap" }
        };
        for (int i = 0; i < _config.Obstacles; i++)
        {
            string name = encounterNames[i % encounterNames.Length];
            QuestKind kind = name is "Snowdrift" or "Cracked ice" or "Tumbleweed" or "Collapsed pillar" or "Fallen log" or "Hunter trap" ? QuestKind.Leap :
                name is "Falling icicles" or "Cactus" or "Falling stones" ? QuestKind.Obstacle : QuestKind.Trap;
            var el = NamedObstacle(name, kind);
            double x = StartX + 170 + i * (FinishX - StartX - 250) / Math.Max(1, _config.Obstacles - 1);
            Canvas.SetLeft(el, x); Canvas.SetTop(el, el is MagicOrbSprite ? GroundY - 100 : GroundY - 26);
            _canvas.Children.Add(el);
            string prompt = QuestTextGenerator.GenerateTrailPrompt(kind, QuestTextGenerator.SeedFor(_region, _level, i + 100), QuestTextGenerator.KeysForRegion(_region), PromptLength);
            var label = new Border { Background = Brushes.Ivory, CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 3, 6, 3),
                Child = new TextBlock { Text = name + "\n" + prompt[..Math.Min(5, prompt.Length)] + "…", TextAlignment = TextAlignment.Center, FontSize = 12 } };
            Canvas.SetLeft(label, x - 24); Canvas.SetTop(label, GroundY - 105 - (i % 2) * 35);
            _canvas.Children.Add(label);
            _obstacles.Add(new Obstacle { Element = el, X = x, Kind = kind, Size = 34, Name = name, Prompt = prompt, Bubble = label });
        }
        for (int i = 0; i < _config.RivalCount; i++)
            SpawnRival(StartX + 240 + i * 200);
        for (int i = 0; i < _config.OrbCount; i++)
            SpawnOrb(StartX + 210 + i * 210);
    }

    private UIElement NamedObstacle(string name, QuestKind kind)
    {
        var art = new Canvas { Width = 64, Height = 60 };
        void Shape(string data, string color) => art.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(data), Fill = (Brush)new BrushConverter().ConvertFromString(color)!, Stroke = Brushes.SlateGray, StrokeThickness = 1.1 });
        switch (name)
        {
            case "Magical orb": return CreateMagicOrb();
            case "Fallen log":
                Shape("M 4,12 L 57,8 Q 68,18 58,33 L 5,37 Q -5,27 4,12 Z", "#9B704D");
                Shape("M 5,16 Q 18,14 18,26 Q 18,37 6,34 Q -1,26 5,16 Z", "#D9B783");
                Shape("M 26,16 L 54,13 55,16 27,19 Z M 26,27 L 53,24 54,27 26,30 Z", "#714D36"); break;
            case "Mountain goat":
                Shape("M 6,18 Q 20,4 39,16 L 43,3 53,8 60,18 48,23 43,21 40,39 34,39 34,25 17,25 15,39 9,39 Z", "#E7DECA");
                Shape("M 47,6 L 43,-10 50,1 52,-8 55,9 Z", "#9C8A70"); break;
            case "Scorpion":
                Shape("M 13,22 Q 24,12 38,21 Q 50,17 48,4 L 42,9 47,-1 Q 62,12 51,28 L 30,35 15,31 5,39 10,27 0,20 6,12 13,22 Z", "#A47350"); break;
            case "Desert jackal":
                return new WolfSprite(70);
            case "Cactus":
                Shape("M 25,38 L 25,19 10,19 7,15 7,1 15,1 15,11 25,11 25,-12 Q 30,-20 36,-12 L 36,6 46,6 46,-3 54,-3 54,13 36,15 36,38 Z", "#5D915E"); break;
            case "Falling icicles":
                Shape("M 5,-24 L 20,-24 14,35 Z M 30,-37 L 44,-37 36,30 Z M 47,-10 L 60,-10 51,35 Z", "#DAF2FF"); break;
            case "Cracked ice":
                Shape("M 0,23 L 64,23 64,39 0,39 Z", "#C6E9FA");
                Shape("M 30,23 L 23,29 37,32 28,39 34,39 43,31 31,28 37,23 Z", "#638396"); break;
            case "Stone guardian":
                Shape("M 23,-8 L 41,-8 41,7 53,9 57,29 45,29 42,21 41,39 32,39 30,24 27,39 18,39 17,20 12,29 3,26 9,9 23,7 Z", "#909D91");
                Shape("M 26,-1 L 29,-1 29,3 26,3 Z M 35,-1 L 38,-1 38,3 35,3 Z", "#D0E7FF"); break;
            case "Ghostly knight":
                Shape("M 18,36 L 18,5 Q 16,-14 34,-14 Q 52,-14 49,5 L 49,36 42,30 36,37 30,30 23,37 Z", "#CBD2EF");
                Shape("M 22,-3 L 44,-3 44,2 22,2 Z M 10,10 L 29,10 28,29 20,36 11,29 Z", "#8791B2"); break;
            case "Hunter trap":
                Shape("M 0,32 L 8,19 16,30 24,19 32,30 40,19 48,32 57,25 62,38 0,38 Z", "#A9A99A"); break;
            case "Magical barrier":
                Shape("M 7,38 Q -2,-25 31,-29 Q 65,-25 57,38 L 49,38 Q 57,-15 31,-20 Q 8,-15 15,38 Z", "#B9A4E0"); break;
            case "Sandstorm":
                Shape("M 2,0 Q 63,-20 57,3 L 17,11 50,15 11,27 44,29 27,40 32,26 0,21 35,10 Z", "#D4A064"); break;
            default: return MakeObstacleVisual(kind);
        }
        return art;
    }

    private UIElement MakeObstacleVisual(QuestKind kind)
    {
        var c = new Canvas { Width = 44, Height = 40, ClipToBounds = false };
        if (_theme == "frozen")
        {
            if (kind == QuestKind.Obstacle)
            {
                c.Children.Add(AddPolyC(c, new[] { new Point(8, 0), new Point(20, 0), new Point(19, 34), new Point(10, 34) }, Brush(0xBF, 0xD9, 0xF0)));
            }
            else if (kind == QuestKind.Leap)
            {
                c.Children.Add(new Ellipse { Width = 34, Height = 14, Fill = Brush(0xCF, 0xE2, 0xF0) });
                Canvas.SetLeft((Ellipse)c.Children[0], 5); Canvas.SetTop((Ellipse)c.Children[0], 24);
            }
            else
            {
                c.Children.Add(new Ellipse { Width = 22, Height = 30, Fill = BrushA(150, 0xCF, 0xE8, 0xF8) });
                Canvas.SetLeft((Ellipse)c.Children[0], 10); Canvas.SetTop((Ellipse)c.Children[0], 4);
            }
        }
        else if (_theme == "desert")
        {
            if (kind == QuestKind.Obstacle)
            {
                c.Children.Add(new Rectangle { Width = 12, Height = 34, Fill = Brush(0x5E, 0x8E, 0x4A) });
                Canvas.SetLeft((Rectangle)c.Children[0], 16); Canvas.SetTop((Rectangle)c.Children[0], 0);
            }
            else if (kind == QuestKind.Leap)
            {
                c.Children.Add(new Ellipse { Width = 30, Height = 16, Fill = Brush(0xB0, 0x7A, 0x3E) });
                Canvas.SetLeft((Ellipse)c.Children[0], 6); Canvas.SetTop((Ellipse)c.Children[0], 22);
            }
            else
            {
                c.Children.Add(new Polygon
                {
                    Points = new PointCollection(new[] { new Point(6, 30), new Point(30, 26), new Point(24, 16), new Point(38, 14), new Point(30, 30), new Point(8, 32) }),
                    Fill = Brush(0x8A, 0x5A, 0x2E)
                });
            }
        }
        else if (_theme == "ruins")
        {
            if (kind == QuestKind.Obstacle)
            {
                c.Children.Add(new Rectangle { Width = 22, Height = 22, Fill = Brush(0x8E, 0x9A, 0x86) });
                Canvas.SetLeft((Rectangle)c.Children[0], 10); Canvas.SetTop((Rectangle)c.Children[0], 12);
            }
            else if (kind == QuestKind.Leap)
            {
                c.Children.Add(new Rectangle { Width = 36, Height = 12, Fill = Brush(0x9C, 0xA8, 0x92) });
                Canvas.SetLeft((Rectangle)c.Children[0], 4); Canvas.SetTop((Rectangle)c.Children[0], 26);
            }
            else
            {
                c.Children.Add(new Ellipse { Width = 20, Height = 28, Fill = BrushA(140, 0x66, 0x66, 0xAA) });
                Canvas.SetLeft((Ellipse)c.Children[0], 11); Canvas.SetTop((Ellipse)c.Children[0], 4);
            }
        }
        else
        {
            if (kind == QuestKind.Obstacle)
            {
                c.Children.Add(new Rectangle { Width = 40, Height = 14, Fill = Brush(0x9A, 0x72, 0x48), RadiusX = 4, RadiusY = 4 });
                Canvas.SetLeft((Rectangle)c.Children[0], 2); Canvas.SetTop((Rectangle)c.Children[0], 24);
            }
            else if (kind == QuestKind.Leap)
            {
                c.Children.Add(new Polygon
                {
                    Points = new PointCollection(new[] { new Point(10, 38), new Point(34, 38), new Point(27, 16), new Point(17, 16) }),
                    Fill = Brush(0x77, 0x88, 0x55)
                });
            }
            else
            {
                c.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = BrushA(200, 0x88, 0xC8, 0xF0) });
                Canvas.SetLeft((Ellipse)c.Children[0], 13); Canvas.SetTop((Ellipse)c.Children[0], 10);
            }
        }
        return c;
    }

    private static UIElement AddPolyC(Canvas c, Point[] pts, Brush b)
    {
        var g = new Polygon { Points = new PointCollection(pts), Fill = b };
        return g;
    }

    private void SpawnRival(double x)
    {
        var sprite = new WolfSprite(100);
        sprite.RenderTransformOrigin = new Point(.5, .5);
        sprite.RenderTransform = new ScaleTransform(-1, 1);
        Canvas.SetLeft(sprite, x); Canvas.SetTop(sprite, GroundY - 61);
        _canvas.Children.Add(sprite);
        var txt = new TextBlock
        {
            Text = "...", FontFamily = new FontFamily("Consolas"), FontSize = 14, FontWeight = FontWeights.Bold,
            Foreground = Brush(0x4A, 0x30, 0x30)
        };
        var border = new Border
        {
            Background = BrushA(0xF0, 0xFF, 0xF0, 0xE8), BorderBrush = Brush(0xC0, 0x90, 0x80),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 3, 8, 3), Child = txt
        };
        Canvas.SetLeft(border, x - 14); Canvas.SetTop(border, GroundY - 92);
        _canvas.Children.Add(border);
        var rival = new RivalWolf
        {
            Sprite = sprite, Bubble = txt, BubbleBorder = border, X = x,
            Speed = (_rng.NextDouble() * 4 + 6 + _level), Points = _config.RivalPoints,
            Prompt = QuestTextGenerator.GenerateTrailPrompt(QuestKind.Rival, QuestTextGenerator.SeedFor(_region, _level, 1 + _rng.Next(1000)), QuestTextGenerator.KeysForRegion(_region), PromptLength)
        };
        rival.Bubble.Text = rival.Prompt[..Math.Min(5, rival.Prompt.Length)] + "…";
        _rivals.Add(rival);
    }

    private void SpawnOrb(double x)
    {
        var c = CreateMagicOrb();
        Canvas.SetLeft(c, x); Canvas.SetTop(c, GroundY - 100);
        _canvas.Children.Add(c);
        _orbs.Add(new Orb { Prompt = QuestTextGenerator.GenerateTrailPrompt(QuestKind.Orb, QuestTextGenerator.SeedFor(_region, _level, 300 + _orbs.Count), QuestTextGenerator.KeysForRegion(_region), PromptLength), Element = c, X = x, Y = GroundY - 100, Phase = _rng.NextDouble() * 6.28, Points = _config.OrbPoints });
    }

    private MagicOrbSprite CreateMagicOrb()
    {
        var sprite = new MagicOrbSprite(_theme);
        _magicOrbs.Add(sprite); return sprite;
    }

    private void DissolveOrb(UIElement element)
    {
        if (_reduced) { _canvas.Children.Remove(element); return; }
        element.RenderTransformOrigin = new Point(.5, .5);
        var expand = new ScaleTransform(1, 1); element.RenderTransform = expand;
        expand.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 1.55, TimeSpan.FromMilliseconds(450)));
        expand.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 1.55, TimeSpan.FromMilliseconds(450)));
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(450));
        fade.Completed += (_, _) => _canvas.Children.Remove(element);
        element.BeginAnimation(OpacityProperty, fade);
    }

    private void NextChallenge()
    {
        if (_finished) return;
        var targets = _obstacles.Select(o => (o.X, o.Kind))
            .Concat(_rivals.Select(r => (r.X, QuestKind.Rival)))
            .Concat(_orbs.Select(o => (o.X, QuestKind.Orb))).OrderBy(t => t.X).ToList();
        if (targets.Count == 0)
        {
            _homeStretch = true; _activeObstacle = null; _targetX = FinishX;
            _prompt = QuestTextGenerator.GenerateTrailPrompt(QuestKind.Leap,
                QuestTextGenerator.SeedFor(_region, _level, 999), QuestTextGenerator.KeysForRegion(_region), HomeStretchLength);
            _pos = 0; RenderBubble();
            _hintText.Text = "The way is clear! Type the last trail to reach your destination. Every correct key moves your wolf.";
            BeginApproach();
            return;
        }
        (_targetX, _challengeKind) = targets[0];
        long seed = QuestTextGenerator.SeedFor(_region, _level, _correct + _attempts + 1);
        _prompt = QuestTextGenerator.GenerateTrailPrompt(_challengeKind, seed, QuestTextGenerator.KeysForRegion(_region), PromptLength);
        if (_challengeKind == QuestKind.Rival) _rivals.OrderBy(r => r.X).First().BubbleBorder.Visibility = Visibility.Collapsed;
        _activeObstacle = _obstacles.FirstOrDefault(o => o.X == _targetX);
        if (_activeObstacle is not null) { _prompt = _activeObstacle.Prompt; _activeObstacle.Bubble.Visibility = Visibility.Collapsed; }
        else if (_challengeKind == QuestKind.Rival) _prompt = _rivals.OrderBy(r => r.X).First().Prompt;
        else if (_challengeKind == QuestKind.Orb) _prompt = _orbs.OrderBy(o => o.X).First().Prompt;
        _pos = 0;
        RenderBubble();
        string action = _challengeKind switch { QuestKind.Leap => "leap over", QuestKind.Obstacle => "dodge", _ => "howl away" };
        _hintText.Text = _activeObstacle is null ? HintFor(_challengeKind) : $"{_activeObstacle.Name}: type the bubble to {action} it. Return to home position.";
        BeginApproach();
    }

    private void BeginApproach()
    {
        foreach (var obstacle in _obstacles) { obstacle.Element.Visibility = Visibility.Collapsed; obstacle.Bubble.Visibility = Visibility.Collapsed; }
        foreach (var rival in _rivals) { rival.Sprite.Visibility = Visibility.Collapsed; rival.BubbleBorder.Visibility = Visibility.Collapsed; }
        foreach (var orb in _orbs) orb.Element.Visibility = Visibility.Collapsed;
        _activeEntity = _homeStretch ? null : _activeObstacle?.Element
            ?? (_challengeKind == QuestKind.Rival ? _rivals.OrderBy(r => r.X).First().Sprite
                : _orbs.OrderBy(o => o.X).First().Element);
        if (_activeEntity is not null) _activeEntity.Visibility = Visibility.Visible;
        _destination.Visibility = _homeStretch ? Visibility.Visible : Visibility.Collapsed;
        _approach = new EncounterApproach(_prompt.Length, _level);
        _encounterName.Text = _homeStretch ? "The final trail home" : _activeObstacle?.Name
            ?? (_challengeKind == QuestKind.Rival ? "Rival wolf — howl!" : "Magical orb — howl!");
        _targetScreenX = SpawnX;
        PositionEncounter();
    }

    private void PositionEncounter()
    {
        if (_activeEntity is not null) Canvas.SetLeft(_activeEntity, _targetScreenX);
        if (_homeStretch) Canvas.SetLeft(_destination, _targetScreenX - (W - 140));
        Canvas.SetLeft(_bubble, Math.Clamp(_targetScreenX - 80, 20, W - 280));
        Canvas.SetTop(_bubble, GroundY - 190);
        _approachText.Text = !_started ? "Start typing to set off!" : $"{(_homeStretch ? "Almost home" : "Incoming encounter")} — {Math.Ceiling(_approach.RemainingSeconds):0}s • Type the whole bubble before it reaches your wolf!";
        _approachText.Foreground = _approach.FractionRemaining < .25 ? Brushes.Firebrick : Brushes.DarkSlateGray;
        _bubble.BorderBrush = _approach.FractionRemaining < .25 ? Brushes.DarkOrange : Brushes.DarkSeaGreen;
    }

    private void AdvanceTrail(double seconds)
    {
        if (!_started || _paused || _suspended || _finished) return;
        if (!_reduced)
        {
            _sceneOffset = (_sceneOffset + seconds * (22 + Math.Min(_level, 10) * 3)) % W;
            for (int i = 0; i < _sceneTiles.Count; i++) Canvas.SetLeft(_sceneTiles[i], i * W - _sceneOffset);
            foreach (var decor in _groundDecor)
            {
                decor.X = ((decor.X + 30 - seconds * (48 + Math.Min(_level, 10) * 4)) % (W + 60) + W + 60) % (W + 60) - 30;
                Canvas.SetLeft(decor.Element, decor.X);
            }
        }
        if (_approach.Advance(seconds))
        {
            // Gentle close call: no lives lost, no fake keystrokes or earned progress.
            _closeCalls++; _combo = 0;
            _hintText.Text = "Close call! Your wolf steps back safely. Keep typing the highlighted character to try this encounter again.";
            _approach.Retry();
            if (!_reduced) _wolf.BeginAnimation(OpacityProperty, new DoubleAnimation(.45, 1, TimeSpan.FromMilliseconds(400)));
        }
        _targetScreenX = EncounterX + (SpawnX - EncounterX) * _approach.FractionRemaining;
        PositionEncounter();
    }

    private string HintFor(QuestKind kind) => kind switch
    {
        QuestKind.Rival => "A rival wolf is blocking the trail! Type the words to howl and scare it away.",
        QuestKind.Orb => "A mischievous orb is floating nearby. Type to howl and dissolve it.",
        QuestKind.Leap => "A log blocks the trail. Type to leap over it.",
        _ => "Type the challenge to keep the wolf moving safely."
    };

    private void RenderBubble()
    {
        _bubbleText.Inlines.Clear();
        for (int i = 0; i < _prompt.Length; i++)
        {
            var run = new System.Windows.Documents.Run(_prompt[i] == ' ' ? "␣" : _prompt[i].ToString());
            run.Foreground = i < _pos ? Brushes.ForestGreen : Brushes.DarkSlateGray;
            if (i == _pos) { run.Background = Brushes.Gold; run.TextDecorations = TextDecorations.Underline; }
            _bubbleText.Inlines.Add(run);
        }
        Canvas.SetLeft(_bubble, Math.Clamp(_targetScreenX - 80, 20, W - 280));
        Canvas.SetTop(_bubble, GroundY - 190);
    }

    private void OnQuestText(object? sender, TextCompositionEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || _finished || _paused || _suspended || _prompt.Length == 0) return;
        char input = e.Text[0];
        if (char.IsControl(input)) return;
        if (!_started) { _started = true; _lastStamp = System.Diagnostics.Stopwatch.GetTimestamp(); }
        _keyFeedback.Text = input == ' ' ? "Key: SPACE" : $"Key: {input}";
        _keyFeedback.Foreground = input == _prompt[_pos] ? Brushes.ForestGreen : Brushes.Firebrick;
        _feedbackTimer?.Stop();
        _feedbackTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _feedbackTimer.Tick += (_, _) => { _feedbackTimer.Stop(); _keyFeedback.Text = ""; };
        _feedbackTimer.Start();
        _attempts++;
        if (input == _prompt[_pos])
        {
            _correct++;
            _pos++;
            // Journey progress is earned by typing; the camera keeps the wolf on the left.
            _wolfX = StartX + (FinishX - StartX) * Math.Min(1, (double)_correct / _requiredCharacters);
            if (!_walking) { _wolf.Walk(_reduced); _walking = true; }

            _combo++;
            _bestCombo = Math.Max(_bestCombo, _combo);
            if (_pos >= _prompt.Length)
            {
                if (_homeStretch)
                {
                    _prompt = ""; _bubble.Visibility = Visibility.Collapsed; _wolfX = FinishX;
                    Canvas.SetLeft(_destination, EncounterX - (W - 140)); UpdateHud();
                    Finish(true); // The final typed character arrives immediately: no automatic finish-line walk.
                    e.Handled = true; return;
                }
                Reward();
                NextChallenge();
            }
            RenderBubble();
        }
        else
        {
            _combo = 0;
            _bubble.Opacity = 0.6;
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
            t.Tick += (s, ev) => { t.Stop(); _bubble.Opacity = 1; };
            t.Start();
        }
        UpdateHud();
        e.Handled = true;
    }

    private void OnQuestKey(object? sender, KeyEventArgs e)
    {
        if (e.IsRepeat || (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != 0)
            e.Handled = true;
    }

    private void OnActivated(object? sender, EventArgs e) { _suspended = false; _lastStamp = System.Diagnostics.Stopwatch.GetTimestamp(); }
    private void OnDeactivated(object? sender, EventArgs e) { _suspended = true; _wolf.Stop(); _walking = false; }


    private void Reward()
    {
        int basePoints = _config.ObstaclePoints;
        if (_activeObstacle is not null)
        {
            _obstacles.Remove(_activeObstacle);
            if (_activeObstacle.Element is MagicOrbSprite) DissolveOrb(_activeObstacle.Element);
            else ClearObstacle(_activeObstacle.Element);
            _canvas.Children.Remove(_activeObstacle.Bubble);
            _dodged++;
            if (_challengeKind == QuestKind.Leap) _jumpT = _reduced ? -1 : 0;
            else if (_challengeKind == QuestKind.Trap) PlayHowl();
            else if (!_reduced) _wolf.BeginAnimation(OpacityProperty, new DoubleAnimation(0.4, 1, TimeSpan.FromMilliseconds(350)));
        }
        else if (_challengeKind == QuestKind.Rival)
        {
            var rival = _rivals.OrderBy(r => r.X).First();
            ScareRival(rival);
            _rivals.Remove(rival);
            basePoints = _config.RivalPoints;
            PlayHowl();
        }
        else if (_challengeKind == QuestKind.Orb)
        {
            var orb = _orbs.OrderBy(o => o.X).First();
            _orbs.Remove(orb);
            _orbsScaredCount++;
            basePoints = _config.OrbPoints;
            DissolveOrb(orb.Element);
            PlayHowl();
        }
        else
        {
            var obstacle = _obstacles.OrderBy(o => o.X).First();
            _obstacles.Remove(obstacle);
            _canvas.Children.Remove(obstacle.Element);
            _canvas.Children.Remove(obstacle.Bubble);
            _dodged++;
            _jumpT = _reduced ? -1 : 0;
        }
        _points += basePoints + _combo / 3;
        UpdateHud();
    }

    private int _rivalsScaredCount;
    private int _orbsScaredCount;

    private void ClearObstacle(UIElement element)
    {
        if (_reduced) { _canvas.Children.Remove(element); return; }
        var motion = new TranslateTransform(); element.RenderTransform = motion;
        var slide = new DoubleAnimation(0, StartX - _targetScreenX - 100, TimeSpan.FromMilliseconds(520));
        slide.Completed += (_, _) => _canvas.Children.Remove(element);
        motion.BeginAnimation(TranslateTransform.XProperty, slide);
    }


    private void ScareRival(RivalWolf r)
    {
        _rivalsScaredCount++;
        if (_reduced)
        {
            _canvas.Children.Remove(r.Sprite);
            _canvas.Children.Remove(r.BubbleBorder);
            return;
        }
        r.Leaving = true;
        var t = new TranslateTransform();
        r.Sprite.RenderTransform = new TransformGroup { Children = { new ScaleTransform(-1, 1), t } };
        var anim = new DoubleAnimation(0, -90, TimeSpan.FromMilliseconds(700)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };

        r.Sprite.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(700)));
        t.BeginAnimation(TranslateTransform.YProperty, anim);
        r.BubbleBorder.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(500)));
        r.Bubble.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(500)));
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(750) };
        timer.Tick += (s, ev) =>
        {
            timer.Stop();
            _canvas.Children.Remove(r.Sprite);
            _canvas.Children.Remove(r.BubbleBorder);
        };
        timer.Start();
    }

    private void PlayHowl()
    {
        _wolf.Howl(_reduced);
        if (_progress.SoundEnabled)
        {
            string sound = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "howl.wav");
            if (System.IO.File.Exists(sound))
                try { new System.Media.SoundPlayer(sound).Play(); } catch (Exception) { }
        }
    }

    private void OnTick(object? sender, object e)
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        double dtMs = System.Diagnostics.Stopwatch.GetElapsedTime(_lastStamp, now).TotalMilliseconds;
        _lastStamp = now;
        if (_paused || _suspended || _finished || dtMs <= 0) return;
        if (_started) _activeMs += dtMs;
        AdvanceTrail(dtMs / 1000);
        dtMs = Math.Min(dtMs, 100);

        // Orbs bob
        if (!_reduced) _orbPhase += dtMs / 700.0;
        foreach (var sprite in _magicOrbs.Where(s => s.Visibility == Visibility.Visible)) sprite.UpdateAppearance(_orbPhase, _reduced);
        foreach (var obstacle in _obstacles.Where(o => o.Element is MagicOrbSprite))
            Canvas.SetTop(obstacle.Element, GroundY - 100 + (_reduced ? 0 : Math.Sin(_orbPhase) * 8));
        foreach (var orb in _orbs.Where(o => !o.Leaving).ToList())
        {
            if (!_reduced) orb.Phase += dtMs / 700.0;
            Canvas.SetTop(orb.Element, orb.Y + Math.Sin(orb.Phase) * 14);
        }

        if (_started && !_walking)
        {
            _wolf.Walk(_reduced); _walking = true;
        }

        // Jump animation
        double jumpOffset = 0;
        if (_jumpT >= 0)
        {
            _jumpT += dtMs;
            double total = 520;
            if (_jumpT >= total)
            {
                _jumpT = -1;
            }
            else
            {
                jumpOffset = Math.Sin(Math.PI * _jumpT / total) * 52;
            }
        }
        Canvas.SetLeft(_wolf, StartX);
        Canvas.SetTop(_wolf, GroundY - 73 - jumpOffset);

        // Falling snow
        if (_theme == "frozen" && !_reduced)
            foreach (var f in _flakes)
            {
                double y = Canvas.GetTop(f) + dtMs / 28.0;
                double x = Canvas.GetLeft(f) + Math.Sin(y / 30.0) * 0.4;
                if (y > GroundY) { y = -4; x = _rng.NextDouble() * W; }
                Canvas.SetTop(f, y);
                Canvas.SetLeft(f, x);
            }

        UpdateHud();
    }

    private void UpdateHud()
    {
        _scoreText.Text = $"Points: {_points}";
        double acc = _attempts == 0 ? 1 : (double)_correct / _attempts;
        _accText.Text = $"Accuracy: {acc:P0}";
        double wpm = _activeMs > 500 ? (_correct / 5.0) / (_activeMs / 60000.0) : 0;
        _wpmText.Text = $"WPM: {wpm:0}";
        _comboText.Text = _combo >= 3 ? $"combo x{_combo}!" : "";
        int dist = (int)((_wolfX - StartX) / (FinishX - StartX) * _config.Distance * 100);
        _distanceText.Text = $"Distance: {Math.Min((int)(_config.Distance * 100), dist)} / {(int)(_config.Distance * 100)}";
    }

    private void Finish(bool won)
    {
        if (_finished) return;
        _finished = true;
        _timer.Stop(); _feedbackTimer?.Stop();
        double acc = _attempts == 0 ? 1 : (double)_correct / _attempts;
        var result = new QuestResult
        {
            Won = won,
            Points = _points,
            Accuracy = acc,
            Correct = _correct,
            Attempts = _attempts,
            Wpm = _activeMs > 0 ? (_correct / 5.0) / (_activeMs / 60000.0) : 0,
            BestCombo = _bestCombo,
            RivalsScared = _rivalsScaredCount,
            OrbsScared = _orbsScaredCount,
            ObstaclesDodged = _dodged
        };
        var key = (_region, _level);
        if (!_progress.QuestBest.TryGetValue(key, out var prev) || result.Points > prev.Points)
            _progress.QuestBest[key] = new QuestBestResult(result.Won, result.Points, result.Accuracy, result.Correct, result.Attempts, result.Wpm, result.BestCombo);
        string reward = _theme switch { "frozen" => "Snow cloak", "desert" => "Oasis scarf", "ruins" => "Moonstone howl", _ => "Forest trail scarf" };
        if (!_progress.EarnedAccessories.Contains(reward)) _progress.EarnedAccessories = _progress.EarnedAccessories.Append(reward).ToArray();
        WolfTrails.Core.Progress.ProgressStore.Save(_progress);
        _wolf.Stop();
        var dlg = new QuestResultDialog(_config.Title, _level, result, _theme, _reduced) { Owner = Window.GetWindow(this) };
        dlg.ShowDialog();
        RequestedMap?.Invoke(this, new RoutedEventArgs());
    }
}

public sealed class QuestResultDialog : CompletionDialog
{
    public QuestResultDialog(string title, int level, QuestResult result, string theme, bool reducedMotion = false)
    {
        Title = "Quest complete";
        Width = 600;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xFB, 0xF5));
        var sp = new StackPanel { Margin = new Thickness(28) };
        string emoji = theme switch
        {
            "frozen" => "The wolf curls up beside its pack.",
            "desert" => "The wolf drinks from the oasis and recovers.",
            "ruins" => "The wolf absorbs the moonstone and grows stronger!",
            _ => "The wolf reaches the den safely."
        };
        sp.Children.Add(new TextBlock { Text = $"{title} — Level {level}", FontSize = 20, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) });
        sp.Children.Add(new TextBlock { Text = emoji, FontSize = 15, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14), Foreground = new SolidColorBrush(Color.FromRgb(0x5A, 0x7A, 0x63)) });
        var scene = new Canvas { Width = 450, Height = 110, Background = new SolidColorBrush(theme == "desert" ? Color.FromRgb(239, 207, 146) : Color.FromRgb(210, 231, 222)), Margin = new Thickness(0, 0, 0, 16) };
        if (theme == "desert")
        {
            var water = new Ellipse { Width = 150, Height = 35, Fill = Brushes.LightSkyBlue };
            Canvas.SetLeft(water, 230); Canvas.SetTop(water, 72); scene.Children.Add(water);
        }
        if (theme == "ruins")
        {
            var moonstone = new Ellipse { Width = 65, Height = 65, Fill = Brushes.LightSteelBlue };
            Canvas.SetLeft(moonstone, 270); Canvas.SetTop(moonstone, 22); scene.Children.Add(moonstone);
            if (!reducedMotion) moonstone.BeginAnimation(OpacityProperty, new DoubleAnimation(.35, 1, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        }
        int packSize = theme == "frozen" ? 3 : 1;
        for (int i = 0; i < packSize; i++)
        {
            var wolf = new WolfSprite(i == 0 ? 150 : 95);
            wolf.Settle(theme, reducedMotion);
            Canvas.SetLeft(wolf, 60 + i * 115); Canvas.SetTop(wolf, i == 0 ? 8 : 45);
            scene.Children.Add(wolf);
        }
        sp.Children.Add(scene);
        string reward = theme switch { "frozen" => "Snow cloak", "desert" => "Oasis scarf", "ruins" => "Moonstone howl", _ => "Forest trail scarf" };
        sp.Children.Add(new TextBlock { Text = $"Reward unlocked: {reward}", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
        sp.Children.Add(new TextBlock { Text = $"Points: {result.Points}", FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
        sp.Children.Add(new TextBlock { Text = $"Accuracy: {result.Accuracy:P0}    WPM: {result.Wpm:0.0}    Best streak: {result.BestCombo}", FontSize = 14, Margin = new Thickness(0, 0, 0, 6) });
        sp.Children.Add(new TextBlock { Text = $"Rivals scared: {result.RivalsScared}   Orbs dissolved: {result.OrbsScared}   Obstacles cleared: {result.ObstaclesDodged}", FontSize = 13, Margin = new Thickness(0, 0, 0, 16), Foreground = new SolidColorBrush(Color.FromRgb(0x5A, 0x7A, 0x63)) });
        BuildCard(sp, "Quest completed!");
    }
}
