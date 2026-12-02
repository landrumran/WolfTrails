using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WolfTrails.Core;
using WolfTrails.Core.Progress;
using WolfTrails.Core.Scoring;

namespace WolfTrails.App.Views;

public sealed class LessonView : UserControl
{
    private readonly MainWindow _shell;
    private readonly ChildProgress _progress;
    private readonly Lesson _lesson;
    private readonly LessonScorer _scorer;
    private readonly List<UIElement> _chars = new();
    private readonly TextBlock _targetText;
    private readonly TextBlock _accuracyText;
    private readonly TextBlock _wpmText;
    private readonly TextBlock _hintText;
    private readonly Border _keyboardRoot;
    private readonly Dictionary<string, Border> _keyBorders = new();
    private readonly Dictionary<string, string> _shiftLabels = new();
    private readonly DispatcherTimer _ticker;
    private readonly WolfSprite _wolf;
    private readonly Border _wolfPath;
    private readonly TextBlock _wolfPathText;
    private bool _isPracticeOnly;
    private bool _wolfStarted;
    private ScrollViewer _textScroll = null!;
    private bool _explicitPause;
    private readonly Dictionary<string, (DateTime Until, bool Correct)> _keyFlashes = new();
    private Window? _owner;

    public LessonView(MainWindow shell, ChildProgress progress, Lesson lesson, bool practiceOnly = false)
    {
        _shell = shell;
        _progress = progress;
        _lesson = lesson;
        _isPracticeOnly = practiceOnly;
        _scorer = new LessonScorer(lesson.Text, new ScoringOptions(PauseThresholdSeconds: 2));

        // Build visual layout
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // story + instruction
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // wolf row
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // typing area
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });   // stats + buttons

        // Row 0: story and instruction
        var top = new StackPanel();
        top.Children.Add(new TextBlock
        {
            Text = $"Region: {lesson.Region}   •   Lesson {lesson.Id}: {lesson.Title}",
            FontSize = 15,
            Foreground = new SolidColorBrush(Color.FromRgb(0x5A, 0x7A, 0x63)),
            Margin = new Thickness(0, 0, 0, 6)
        });
        top.Children.Add(new TextBlock
        {
            Text = lesson.Instruction,
            FontSize = 15,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(0x2E, 0x4A, 0x3B)),
            Margin = new Thickness(0, 0, 0, 4)
        });

        if (lesson.NewKeys.Any())
        {
            var keysLine = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            keysLine.Children.Add(new TextBlock
            {
                Text = "New keys this lesson:  ",
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
            foreach (var key in lesson.NewKeys)
            {
                var chip = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xC0, 0x4E)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0xB0, 0x8A, 0x2E)),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 0, 6, 0),
                    Padding = new Thickness(8, 2, 8, 2),
                    Child = new TextBlock { Text = key.Display, FontSize = 14, FontWeight = FontWeights.Bold }
                };
                keysLine.Children.Add(chip);
            }
            top.Children.Add(keysLine);
        }
        Grid.SetRow(top, 0);
        root.Children.Add(top);

        // Row 1: wolf walks along a path as the child types
        var wolfRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        _wolf = new WolfSprite(64);
        wolfRow.Children.Add(_wolf);
        _wolfPath = new Border
        {
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(Color.FromRgb(0xE7, 0xF0, 0xE2)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x9D, 0xB8, 0xA5)),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(14, 0, 14, 0),
            Padding = new Thickness(12, 2, 12, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _wolfPathText = new TextBlock
            {
                Text = "The wolf waits for you to type.",
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromRgb(0x5A, 0x7A, 0x63))
            }
        };
        wolfRow.Children.Add(_wolfPath);
        Grid.SetRow(wolfRow, 1);
        root.Children.Add(wolfRow);

        // Row 2: typing area with per-char markers + on-screen keyboard
        var typePanel = new Grid();
        typePanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        typePanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        typePanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        _hintText = new TextBlock
        {
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x4B, 0x0F)),
            Margin = new Thickness(0, 0, 0, 8),
            MinHeight = 24
        };
        Grid.SetRow(_hintText, 0);
        typePanel.Children.Add(_hintText);

        var runs = new List<UIElement>();
        for (int i = 0; i < lesson.Text.Length; i++)
        {
            char ch = lesson.Text[i];
            bool isSpace = ch == ' ';
            var run = new TextBlock
            {
                Text = isSpace ? "\u2423" : ch.ToString(),
                FontFamily = new FontFamily("Consolas"),
                FontSize = isSpace ? 22 : 34,
                Margin = new Thickness(1, 0, 1, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            if (isSpace) run.Opacity = 0.45;
            runs.Add(run);
            _chars.Add(run);
        }
        var wrap = new WrapPanel { Margin = new Thickness(0, 10, 0, 10) };
        foreach (var r in runs) wrap.Children.Add(r);
        _targetText = new TextBlock { Visibility = Visibility.Collapsed };
        _textScroll = new ScrollViewer { Content = wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(_textScroll, 1);
        typePanel.Children.Add(_textScroll);

        _keyboardRoot = BuildKeyboard(lesson);
        _keyboardRoot.Height = 260;
        Grid.SetRow(_keyboardRoot, 2);
        typePanel.Children.Add(_keyboardRoot);

        Grid.SetRow(typePanel, 2);
        root.Children.Add(typePanel);

        // Row 3: stats + buttons
        var bottom = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 12, 0, 0) };
        var pauseBtn = new Button { Content = "Pause", Height = 40, Width = 100, Margin = new Thickness(0, 0, 6, 0) };
        pauseBtn.Click += OnPause;
        DockPanel.SetDock(pauseBtn, Dock.Left);
        var quitBtn = new Button { Content = "Back to Map", Height = 40, Width = 130, Margin = new Thickness(0, 0, 6, 0) };
        quitBtn.Click += (s, e) => _shell.ShowMap();
        DockPanel.SetDock(quitBtn, Dock.Left);

        var stats = new StackPanel { Orientation = Orientation.Horizontal };
        stats.Children.Add(new TextBlock { Text = "Accuracy: ", FontSize = 15, VerticalAlignment = VerticalAlignment.Center });
        _accuracyText = new TextBlock { Text = "100%", FontSize = 15, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        stats.Children.Add(_accuracyText);
        stats.Children.Add(new TextBlock { Text = "WPM: ", FontSize = 15, VerticalAlignment = VerticalAlignment.Center });
        _wpmText = new TextBlock { Text = "0", FontSize = 15, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
        stats.Children.Add(_wpmText);
        DockPanel.SetDock(stats, Dock.Right);
        bottom.Children.Add(stats);
        bottom.Children.Add(quitBtn);
        bottom.Children.Add(pauseBtn);
        Grid.SetRow(bottom, 3);
        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var scroll = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        layout.Children.Add(scroll);
        Grid.SetRow(bottom, 1); bottom.Margin = new Thickness(16, 8, 16, 12); layout.Children.Add(bottom);
        Content = layout;
        SizeChanged += (_, _) => { _keyboardRoot.Height = Math.Clamp(Math.Min((ActualWidth - 64) * .4, ActualHeight * .48), 230, 360); root.Height = Math.Max(_keyboardRoot.Height + 240, ActualHeight - 64); };

        // Focus + input
        Focusable = true;
        GotKeyboardFocus += OnGotFocus;
        LostKeyboardFocus += OnLostFocus;
        PreviewKeyDown += OnKeyDown;
        PreviewKeyUp += (_, _) => Dispatcher.BeginInvoke(new Action(UpdateKeyboardLabels));
        Loaded += (_, _) => { _owner = Window.GetWindow(this); if (_owner is not null) { _owner.Deactivated += OnWindowInactive; _owner.Activated += OnWindowActive; } };
        Unloaded += (_, _) => { _ticker?.Stop(); if (_owner is not null) { _owner.Deactivated -= OnWindowInactive; _owner.Activated -= OnWindowActive; } };
        PreviewTextInput += OnTextInput;
        DataObject.AddPastingHandler(this, OnPasteBlocked);

        _ticker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _ticker.Tick += OnTick;
        _ticker.Start();

        _wolf.Walk(_progress.ReducedMotion);
        UpdateProgressVisuals();
        _shell.UpdateStatus($"Type the text. Current accuracy: 100%.");
        Dispatcher.BeginInvoke(new Action(() => Keyboard.Focus(this)), DispatcherPriority.Input);
    }

    private void OnGotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_explicitPause) _scorer.Resume();
    }

    private void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // auto-pause when focus leaves
        _scorer.Pause();
        UpdateStats();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        UpdateStats();
        foreach (var key in _keyFlashes.Where(k => k.Value.Until <= DateTime.UtcNow).Select(k => k.Key).ToArray()) _keyFlashes.Remove(key);
        if (!_scorer.Finished) HighlightKey(_lesson.Text[_scorer.Snapshot().Position]);
    }

    private void OnWindowInactive(object? sender, EventArgs e) => _scorer.Pause();
    private void OnWindowActive(object? sender, EventArgs e) { if (!_explicitPause) _scorer.Resume(); }

    private void OnPause(object sender, RoutedEventArgs e)
    {
        _explicitPause = !_explicitPause;
        if (_explicitPause) _scorer.Pause(); else { _scorer.Resume(); Focus(); }
        if (sender is Button button) button.Content = _explicitPause ? "Resume" : "Pause";
        _hintText.Text = _explicitPause ? "Paused. Press Resume to continue." : "Return to your home position.";
        UpdateStats();
    }

    private void OnPasteBlocked(object sender, DataObjectPastingEventArgs e)
    {
        e.CancelCommand();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.IsRepeat || (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != 0) { e.Handled = true; return; }
        Dispatcher.BeginInvoke(new Action(UpdateKeyboardLabels));
        if (e.Key == Key.Tab) return;
        // Block paste and navigation keys from counting
        if (e.Key == Key.System && e.SystemKey == Key.Insert)
        {
            e.Handled = true;
            return;
        }
        // Ignore modifiers and navigation
        if (IsNonCountingKey(e.Key))
        {
            e.Handled = true;
            _scorer.IgnoreKey();
            return;
        }
        // We will rely on PreviewTextInput for character input to detect shift properly
    }

    private static bool IsNonCountingKey(Key key)
    {
        return key is Key.LeftShift or Key.RightShift
            or Key.LeftCtrl or Key.RightCtrl
            or Key.LeftAlt or Key.RightAlt
            or Key.Tab or Key.Back or Key.Delete or Key.Home or Key.End
            or Key.PageUp or Key.PageDown
            or Key.Left or Key.Right or Key.Up or Key.Down
            or Key.CapsLock or Key.NumLock or Key.Scroll or Key.PrintScreen
            or Key.LWin or Key.RWin
            or Key.System;
    }

    private void OnTextInput(object sender, TextCompositionEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text))
            return;
        if (_scorer.Paused) { e.Handled = true; return; }
        char input = e.Text[0];
        char physicalInput = input;
        if (char.IsControl(input)) return;
        var inputFinger = FingerMap.Get(input);
        bool leftHand = inputFinger is Finger.LeftPinky or Finger.LeftRing or Finger.LeftMiddle or Finger.LeftIndex;
        bool shiftHeld = Keyboard.IsKeyDown(leftHand ? Key.RightShift : Key.LeftShift);
        if (char.IsUpper(input) && !shiftHeld) { input = '\0'; _hintText.Text = "Hold the opposite-hand Shift key for a capital."; }
        e.Handled = true;
        var snapshot = _scorer.Record(input);
        _scorer.MarkActivity();
        FlashKey(physicalInput, snapshot.Hint is null);
        if (snapshot.Hint is not null)
        {
            _hintText.Text = snapshot.Hint;
        }
        else
        {
            _hintText.Text = string.Empty;

            if (!_wolfStarted)
            {
                _wolfStarted = true;
                _wolfPathText.Text = "The wolf starts walking!";
            }
            else
            {
                _wolfPathText.Text = _scorer.Finished
                    ? "The wolf reached the end of the trail!"
                    : "The wolf keeps trotting along the trail.";
            }
        }
        UpdateProgressVisuals();
        UpdateStats();
        if (snapshot.Finished)
        {
            _ticker.Stop();
            ShowResults(snapshot);
        }
    }

    private void ShowResults(ScoringSnapshot snapshot)
    {
        var result = new LessonResult(
            _lesson.Id,
            DateTime.Now,
            snapshot.Accuracy,
            snapshot.Wpm,
            snapshot.Attempts,
            snapshot.CorrectAttempts);

        bool unlocked = snapshot.Accuracy >= 0.9;
        string message = unlocked
            ? $"Wonderful! Accuracy {snapshot.Accuracy:P0} — the wolf wags its tail."
            : $"Good try! Accuracy {snapshot.Accuracy:P0}. Try again to help the wolf keep moving.";

        // Save progress (only for non-practice runs)
        if (!_isPracticeOnly)
        {
            if (unlocked)
            {
                ProgressStore.RecordCompletion(_progress, result);
                AwardRegionRewards();
            }
            ProgressStore.Save(_progress);
        }

        var dlg = new ResultsDialog(_lesson, result, unlocked, message) { Owner = Window.GetWindow(this) };
        dlg.ShowDialog();
        if (dlg.RetryRequested)
        {
            _shell.RestartLesson(_lesson, _isPracticeOnly);
            return;
        }
        _shell.RefreshMap();
        _shell.ShowMap();
    }

    private void AwardRegionRewards()
    {
        if (RewardCatalog.ForRegion(_lesson.Region) is not (var badge, var accessory))
            return;
        var allDone = CurriculumData.All
            .Where(l => l.Region == _lesson.Region)
            .All(l => _progress.CompletedLessons.TryGetValue(l.Id, out var r) && r.Accuracy >= 0.9);
        if (allDone)
        {
            if (!_progress.EarnedBadges.Contains(badge))
                _progress.EarnedBadges = _progress.EarnedBadges.Append(badge).ToArray();
            if (!_progress.EarnedAccessories.Contains(accessory))
                _progress.EarnedAccessories = _progress.EarnedAccessories.Append(accessory).ToArray();
        }
    }

    private void UpdateStats()
    {
        var s = _scorer.Snapshot();
        _accuracyText.Text = s.Accuracy == 0 ? "—" : $"{s.Accuracy * 100:0}%";
        _wpmText.Text = s.Wpm.ToString("0");
    }

    private void UpdateProgressVisuals()
    {
        var pos = _scorer.Snapshot().Position;
        for (int i = 0; i < _chars.Count; i++)
        {
            var el = (TextBlock)_chars[i];
            bool isSpace = _lesson.Text[i] == ' ';
            if (i < pos)
            {
                el.Visibility = Visibility.Visible;
                el.Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x8F, 0x5E));
                el.FontWeight = FontWeights.Normal;
                el.Opacity = isSpace ? 0.5 : 1.0;
            }
            else if (i == pos)
            {
                el.Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0x8A, 0x2E));
                el.FontWeight = FontWeights.Bold;
                el.Opacity = isSpace ? 0.9 : 1.0;
            }
            else
            {
                el.Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x2A, 0x24));
                el.FontWeight = FontWeights.Normal;
                el.Opacity = isSpace ? 0.45 : 1.0;
            }
        }
        if (pos < _lesson.Text.Length)
        {
            HighlightKey(_lesson.Text[pos]);
            ((FrameworkElement)_chars[pos]).BringIntoView();
        }
    }

    private Border BuildKeyboard(Lesson lesson)
    {
        var root = new StackPanel { Width = 660 };
        root.Children.Add(BuildKeyboardRow(new[] { "`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" }, 0, lesson));
        root.Children.Add(BuildKeyboardRow(new[] { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p", "[", "]", "\\" }, 12, lesson));
        root.Children.Add(BuildKeyboardRow(new[] { "a", "s", "d", "f", "g", "h", "j", "k", "l", ";", "'" }, 30, lesson));
        var bottom = new StackPanel { Orientation = Orientation.Horizontal };
        bottom.Children.Add(BuildKey("Shift (left)", 80, Finger.LeftPinky, lesson));
        foreach (var key in new[] { "z", "x", "c", "v", "b", "n", "m", ",", ".", "/" }) bottom.Children.Add(BuildKey(key, 44, FingerMap.Get(key[0]), lesson));
        bottom.Children.Add(BuildKey("Shift (right)", 80, Finger.RightPinky, lesson));
        root.Children.Add(bottom);
        var space = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        space.Children.Add(BuildKey("Space", 340, Finger.Any, lesson));
        root.Children.Add(space);
        return new Border { BorderBrush = Brushes.DarkSeaGreen, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(8),
            Child = new Viewbox { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Stretch, Child = root } };
    }

    private StackPanel BuildKeyboardRow(string[] keys, int indent, Lesson lesson)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(indent, 2, 0, 2) };
        foreach (var k in keys)
        {
            row.Children.Add(BuildKey(k, 44, FingerMap.Get(k[0]), lesson));
        }
        return row;
    }

    private Border BuildKey(string display, double width, Finger finger, Lesson lesson)
    {
        var border = new Border
        {
            Width = width,
            Height = 44,
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1.5),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x9D, 0xB8, 0xA5)),
            Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF)),
            Margin = new Thickness(2),
            Tag = new { display, finger }
        };

        string primaryText;
        string? secondaryText = null;
        if (display == "Space")
        {
            primaryText = "SPACE";
        }
        else if (display == "Shift (left)")
        {
            primaryText = "\u21E9 SHIFT";
        }
        else if (display == "Shift (right)")
        {
            primaryText = "SHIFT \u21E7";
        }
        else
        {
            primaryText = display;
            string? shifted = ShiftSymbol(char.ToLowerInvariant(display[0]));
            if (shifted is not null)
                secondaryText = shifted;
        }

        var stack = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (secondaryText is not null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = secondaryText,
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x5A, 0x7A, 0x63)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, -1)
            });
        }
        stack.Children.Add(new TextBlock
        {
            Text = primaryText,
            FontSize = display == "Space" || display.StartsWith("Shift") ? 11 : 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x2A, 0x24)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        border.Child = stack;

        string lookup;
        if (display == "Space") lookup = " ";
        else if (display.StartsWith("Shift")) lookup = display;
        else lookup = char.ToLowerInvariant(display[0]).ToString();
        _keyBorders[lookup] = border;
        if (secondaryText is not null)
            _shiftLabels[lookup] = secondaryText;
        return border;
    }

    private static string? ShiftSymbol(char baseChar)
    {
        return baseChar switch
        {
            '`' => "~",
            '1' => "!", '2' => "@", '3' => "#", '4' => "$", '5' => "%",
            '6' => "^", '7' => "&", '8' => "*", '9' => "(", '0' => ")",
            '-' => "_", '=' => "+",
            'q' => "Q", 'w' => "W", 'e' => "E", 'r' => "R", 't' => "T",
            'y' => "Y", 'u' => "U", 'i' => "I", 'o' => "O", 'p' => "P",
            '[' => "{", ']' => "}", '\\' => "|",
            'a' => "A", 's' => "S", 'd' => "D", 'f' => "F", 'g' => "G",
            'h' => "H", 'j' => "J", 'k' => "K", 'l' => "L",
            ';' => ":", '\'' => "\"",
            'z' => "Z", 'x' => "X", 'c' => "C", 'v' => "V", 'b' => "B",
            'n' => "N", 'm' => "M",
            ',' => "<", '.' => ">", '/' => "?",
            _ => null
        };
    }

    private string BaseKey(char c)
    {
        string lower = char.ToLowerInvariant(c).ToString();
        return _shiftLabels.FirstOrDefault(kv => kv.Value == c.ToString()).Key ?? lower;
    }

    private void UpdateKeyboardLabels()
    {
        bool shifted = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
        foreach (var pair in _keyBorders.Where(k => k.Key.Length == 1 && k.Key != " ")) SwapKeyLabel(pair.Value, pair.Key, shifted);
    }


    private bool _shiftNeeded = false;

    private void HighlightKey(char c)
    {
        _shiftNeeded = char.IsUpper(c) || "~!@#$%^&*()_+{}|:\"<>?".Contains(c);
        if (!_explicitPause && !_hintText.Text.StartsWith("Not quite"))
        {
            string fingerName = System.Text.RegularExpressions.Regex.Replace(FingerMap.Get(c).ToString(), "([a-z])([A-Z])", "$1 $2").ToLowerInvariant();
            _hintText.Text = c == ' ' ? "Next: SPACE — use a thumb, then return to home position." : $"Next: {c} — {fingerName} finger. Return to home position.";
        }
        char lower = char.ToLowerInvariant(c);
        string lookup = BaseKey(c);
        if (lower == '\\') lookup = "\\";

        // Reset all keys (except the last filled one)
        foreach (var kv in _keyBorders)
        {

            kv.Value.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF));
            kv.Value.BorderBrush = new SolidColorBrush(Color.FromRgb(0x9D, 0xB8, 0xA5));
            kv.Value.BorderThickness = new Thickness(1.5);
        }

        // Pending key: gold outline glow; when shift is needed the key
        // shows the shifted symbol (e.g. "1" becomes "!").
        if (_keyBorders.TryGetValue(lookup, out var b))
        {
            b.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xF6, 0xDC));
            b.BorderBrush = new SolidColorBrush(Color.FromRgb(0xB0, 0x8A, 0x2E));
            b.BorderThickness = new Thickness(3);
            UpdateKeyboardLabels();
        }

        // Shift key shown as held when the next character is uppercase.
        if (_shiftNeeded)
        {
            var finger = FingerMap.Get(c);
            var shiftKey = finger is Finger.LeftPinky or Finger.LeftRing or Finger.LeftMiddle or Finger.LeftIndex ? "Shift (right)" : "Shift (left)";
            if (_keyBorders.TryGetValue(shiftKey, out var sb))
            {
                sb.Background = new SolidColorBrush(Color.FromRgb(0xD6, 0xE8, 0xF5));
                sb.BorderBrush = new SolidColorBrush(Color.FromRgb(0x4A, 0x7A, 0xB0));
                sb.BorderThickness = new Thickness(2.5);
            }
        }
        foreach (var flash in _keyFlashes)
            if (_keyBorders.TryGetValue(flash.Key, out var pressed))
            {
                pressed.Background = flash.Value.Correct ? Brushes.LightGreen : Brushes.LightCoral;
                pressed.BorderBrush = flash.Value.Correct ? Brushes.ForestGreen : Brushes.Firebrick;
                pressed.BorderThickness = new Thickness(3);
            }
    }

    private void SwapKeyLabel(Border border, string lookup, bool showShifted)
    {
        if (border.Child is not StackPanel sp || sp.Children.Count < 1) return;
        var primary = (TextBlock)sp.Children[sp.Children.Count - 1];
        if (showShifted)
        {
            if (_shiftLabels.TryGetValue(lookup, out var shifted))
                primary.Text = shifted;
        }
        else
        {
            primary.Text = lookup;
        }
    }

    private void FlashKey(char c, bool correct)
    {
        _keyFlashes[BaseKey(c)] = (DateTime.UtcNow.AddMilliseconds(400), correct);
    }
}

public sealed class ResultsDialog : CompletionDialog
{
    public ResultsDialog(Lesson lesson, LessonResult result, bool unlocked, string message)
    {
        Title = "Lesson complete";
        Width = 510;
        Height = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xFB, 0xF5));
        var sp = new StackPanel { Margin = new Thickness(24) };
        sp.Children.Add(new TextBlock
        {
            Text = $"Lesson {lesson.Id} — {lesson.Title}",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 10)
        });
        sp.Children.Add(new TextBlock
        {
            Text = message,
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        });
        sp.Children.Add(new TextBlock
        {
            Text = $"Accuracy: {result.Accuracy:P0}    WPM: {result.Wpm:0.0}",
            FontSize = 15,
            Margin = new Thickness(0, 0, 0, 16)
        });
        BuildCard(sp, unlocked ? "Trail completed!" : "Keep exploring!", allowRetry: !unlocked);
    }
}

public sealed class ProgressWindow : Window
{
    public ProgressWindow(ChildProgress progress)
    {
        Title = "My Progress";
        Width = 620;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xFB, 0xF5));
        var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(20) };
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = $"Welcome, {progress.Name}!  Your wolf is {progress.WolfName}.", FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
        sp.Children.Add(new TextBlock { Text = $"Completed lessons: {progress.CompletedLessons.Count} / 40", FontSize = 15, Margin = new Thickness(0, 0, 0, 6) });
        sp.Children.Add(new TextBlock { Text = $"Badges: {string.Join(", ", progress.EarnedBadges.DefaultIfEmpty("none"))}", FontSize = 14, Margin = new Thickness(0, 0, 0, 6) });
        sp.Children.Add(new TextBlock { Text = $"Accessories: {string.Join(", ", progress.EarnedAccessories.DefaultIfEmpty("none"))}", FontSize = 14, Margin = new Thickness(0, 0, 0, 16) });
        foreach (var quest in progress.QuestBest.OrderBy(q => q.Key.region).ThenBy(q => q.Key.level))
            sp.Children.Add(new TextBlock { Text = $"Quest: {quest.Key.region}, level {quest.Key.level} — {quest.Value.Points} points, {quest.Value.Accuracy:P0}, {quest.Value.Wpm:0.0} WPM, best streak {quest.Value.BestCombo}", FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        foreach (var region in CurriculumData.All.GroupBy(l => l.Region))
        {
            sp.Children.Add(new TextBlock { Text = region.Key, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
            foreach (var lesson in region.OrderBy(l => l.Id))
            {
                string status;
                if (progress.BestResults.TryGetValue(lesson.Id, out var best))
                    status = $"best {best.Accuracy:P0} / {best.Wpm:0.0} wpm";
                else
                    status = "not started";
                sp.Children.Add(new TextBlock { Text = $"  Lesson {lesson.Id}: {lesson.Title} — {status}", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x2A, 0x24)) });
            }
        }
        var close = new Button { Content = "Close", Width = 120, Height = 34, Margin = new Thickness(0, 20, 0, 0) };
        close.Click += (s, e) => Close();
        sp.Children.Add(close);
        sv.Content = sp;
        Content = sv;
    }
}

public sealed class SettingsWindow : Window
{
    public SettingsWindow(ChildProgress progress)
    {
        Title = "Settings";
        Width = 420;
        Height = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xFB, 0xF5));
        var sp = new StackPanel { Margin = new Thickness(24) };
        var sound = new CheckBox { Content = "Play gentle sounds", IsChecked = progress.SoundEnabled, FontSize = 15, Margin = new Thickness(0, 0, 0, 10) };
        var motion = new CheckBox { Content = "Reduce motion", IsChecked = progress.ReducedMotion, FontSize = 15, Margin = new Thickness(0, 0, 0, 10) };
        var save = new Button { Content = "Save", Width = 120, Height = 34, Margin = new Thickness(0, 12, 0, 0) };
        save.Click += (s, e) =>
        {
            progress.SoundEnabled = sound.IsChecked == true;
            progress.ReducedMotion = motion.IsChecked == true;
            WolfTrails.Core.Progress.ProgressStore.Save(progress);
            Close();
        };
        sp.Children.Add(sound);
        sp.Children.Add(motion);
        sp.Children.Add(save);
        var reset = new Button { Content = "Reset this adventurer’s progress", Padding = new Thickness(8), Margin = new Thickness(0, 24, 0, 0) };
        reset.Click += (_, _) => {
            if (MessageBox.Show(this, $"Start over for {progress.Name}? This clears their lessons, scores and rewards only. Other adventurers are not affected.", "Reset progress?", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            ProgressStore.Reset(progress); Close();
        };
        sp.Children.Add(reset);
        Content = new ScrollViewer { Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
