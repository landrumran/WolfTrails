using System.Reflection;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WolfTrails.App;
using WolfTrails.App.Views;
using WolfTrails.Core;
using WolfTrails.Core.Progress;

internal static class Program
{
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static object? Field(object o, string name) => o.GetType().GetField(name, Private)!.GetValue(o);
    private static void Set(object o, string name, object value) => o.GetType().GetField(name, Private)!.SetValue(o, value);
    private static object? Call(object o, string name, params object?[] args) => o.GetType().GetMethods(Private | BindingFlags.DeclaredOnly).Single(m => m.Name == name)!.Invoke(o, args);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); Console.WriteLine("PASS " + message); }
    private static IEnumerable<T> Visuals<T>(DependencyObject root) where T : DependencyObject
    {
        if (root is T item) yield return item;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Visuals<T>(VisualTreeHelper.GetChild(root, i))) yield return child;
    }
    private static void Render(FrameworkElement view, string name, int width = 1100, int height = 600, double dpi = 96)
    {
        view.Measure(new Size(width, height)); view.Arrange(new Rect(0, 0, width, height)); view.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)(width * dpi / 96), (int)(height * dpi / 96), dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(System.IO.Path.Combine("C:\\WolfTrails\\scratch\\verification", name + ".png")); encoder.Save(file);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            Directory.CreateDirectory("C:\\WolfTrails\\scratch\\verification");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            if (args.Contains("--preview-result"))
            {
                var preview = new ResultsDialog(CurriculumData.All[5], new LessonResult(6, DateTime.Now, .96, 18, 50, 48), true, "Wonderful! Your wolf found another trail. Your progress is saved.");
                preview.ShowInTaskbar = true; preview.ShowDialog(); app.Shutdown(); return 0;
            }
            foreach (CompletionDialog dialog in new CompletionDialog[] {
                new ResultsDialog(CurriculumData.All[5], new LessonResult(6, DateTime.Now, .96, 18, 50, 48), true, "Wonderful! Your wolf found another trail. Your progress is saved."),
                new QuestResultDialog("The Forest Trek", 1, new QuestResult { Won = true, Points = 80, Accuracy = .96, Wpm = 18, BestCombo = 14 }, "forest", true) })
            {
                dialog.Show(); dialog.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Check(dialog.WindowStyle == WindowStyle.None && dialog.ResizeMode == ResizeMode.NoResize, dialog.Title + " has no standard window chrome or resizing");
                Check(dialog.ContinueButton.IsDefault && dialog.ContinueButton.IsKeyboardFocused, dialog.Title + " continue button is focused and accepts Enter");
                Render((FrameworkElement)dialog.Content, dialog is ResultsDialog ? "lesson-result-styled" : "quest-result-styled", (int)dialog.ActualWidth, (int)dialog.ActualHeight);
                var source = PresentationSource.FromVisual(dialog)!;
                dialog.ContinueButton.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent });
                dialog.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Check(!dialog.IsVisible, dialog.Title + " closes when Enter reaches the focused button");
            }
            foreach (var action in new[] { "enter", "forest", "escape" })
            {
                var failed = new ResultsDialog(CurriculumData.All[0], new LessonResult(1, DateTime.Now, .8, 10, 50, 40), false, "Good try! Try again to help the wolf keep moving.");
                failed.Show(); failed.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Check(failed.ContinueButton.Content.ToString() == "Try again" && failed.ContinueButton.IsDefault && failed.ContinueButton.IsKeyboardFocused, "failed lesson focuses default Try again");
                Check(!failed.ContinueButton.IsCancel && failed.ForestButton is { IsCancel: true, IsDefault: false }, "forest is the separate cancel action");
                if (action == "enter") Render((FrameworkElement)failed.Content, "lesson-failed-retry", (int)failed.ActualWidth, (int)failed.ActualHeight);
                if (action == "forest") failed.ForestButton!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                else failed.ContinueButton.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(failed)!, 0, action == "enter" ? Key.Enter : Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent });
                failed.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Check(!failed.IsVisible && failed.RetryRequested == (action == "enter"), "failed lesson " + action + " selects the right route");
            }
            foreach (var practiceOnly in new[] { false, true })
            {
                var retryProgress = new ChildProgress();
                var retryShell = new MainWindow(retryProgress);
                retryShell.Show();
                var exactLesson = CurriculumData.All[0] with { Text = "fj fj", Title = "Retry verification" };
                retryShell.RestartLesson(exactLesson, practiceOnly);
                var host = (ContentControl)typeof(MainWindow).GetField("MainContent", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(retryShell)!;
                var original = (LessonView)host.Content;
                var scorer = (WolfTrails.Core.Scoring.LessonScorer)Field(original, "_scorer")!;
                scorer.Record('x'); scorer.Record('x');
                foreach (char c in exactLesson.Text) scorer.Record(c);
                ((DispatcherTimer)Field(original, "_ticker")!).Stop();
                bool selectedRetry = false;
                var retryTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                retryTimer.Tick += (_, _) => {
                    var dialog = app.Windows.OfType<ResultsDialog>().FirstOrDefault();
                    if (dialog == null) return;
                    retryTimer.Stop();
                    dialog.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                    dialog.ContinueButton.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(dialog)!, 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent });
                    selectedRetry = dialog.RetryRequested;
                };
                retryTimer.Start();
                Call(original, "ShowResults", scorer.Snapshot());
                retryTimer.Stop();
                var fresh = (LessonView)host.Content;
                Check(selectedRetry && !ReferenceEquals(original, fresh), "Enter opens a fresh lesson after failure");
                Check((Lesson)Field(fresh, "_lesson")! == exactLesson && (bool)Field(fresh, "_isPracticeOnly")! == practiceOnly, "retry preserves exact exercise and practice mode");
                var reset = ((WolfTrails.Core.Scoring.LessonScorer)Field(fresh, "_scorer")!).Snapshot();
                Check(reset.Attempts == 0 && reset.Position == 0 && reset.ActiveSeconds == 0, "retry resets scoring and timing");
                Check(retryProgress.CompletedLessons.Count == 0 && retryProgress.EarnedBadges.Length == 0, "failed retry never awards completion or badges");
                ((DispatcherTimer)Field(fresh, "_ticker")!).Stop(); retryShell.Close();
            }
            var orbGallery = new Grid { Background = new SolidColorBrush(Color.FromRgb(238, 245, 233)) };
            foreach (string theme in new[] { "forest", "frozen", "desert", "ruins" })
            {
                int column = orbGallery.ColumnDefinitions.Count;
                orbGallery.ColumnDefinitions.Add(new ColumnDefinition());
                var art = new MagicOrbSprite(theme);
                Check(art.Children.Count >= 12, theme + " orb uses layered vector artwork and sparkles");
                art.UpdateAppearance(2, false);
                double animatedGlow = art.Children[0].Opacity;
                art.UpdateAppearance(4, false);
                Check(art.Children[0].Opacity != animatedGlow, theme + " orb glow animates gently");
                art.UpdateAppearance(0, true);
                double stillGlow = art.Children[0].Opacity;
                art.UpdateAppearance(9, true);
                Check(art.Children[0].Opacity == stillGlow, theme + " reduced-motion orb remains still");
                var card = new StackPanel { Margin = new Thickness(16) };
                card.Children.Add(new TextBlock { Text = theme.ToUpperInvariant(), FontSize = 16, Foreground = Brushes.DarkSlateGray, HorizontalAlignment = HorizontalAlignment.Center });
                card.Children.Add(new Viewbox { Width = 160, Height = 160, Child = art });
                Grid.SetColumn(card, column); orbGallery.Children.Add(card);
                var orbQuest = new QuestView(new ChildProgress(), "First Pawprints", 1, new QuestConfig { Title = "Moonlit magic", Obstacles = 0, RivalCount = 0, OrbCount = 1 }, theme);
                var orbEntity = ((List<Orb>)Field(orbQuest, "_orbs")!).Single();
                Check(orbEntity.Element is MagicOrbSprite, theme + " approaching orb uses the new artwork");
                Set(orbQuest, "_started", true); Call(orbQuest, "AdvanceTrail", 11.0);
                Render(orbQuest, "styled-orb-quest-" + theme);
                ((DispatcherTimer)Field(orbQuest, "_timer")!).Stop();
            }
            Render(orbGallery, "styled-orb-gallery", 850, 220, 144);
            foreach (string theme in new[] { "forest", "frozen", "desert", "ruins" })
            {
                var progress = new ChildProgress();
                var config = new QuestConfig { Title = theme, Story = "Verification", Obstacles = 5, RivalCount = 2, OrbCount = 2 };
                var view = new QuestView(progress, theme, 1, config, theme);
                Render(view, "quest-" + theme);
                var timer = (DispatcherTimer)Field(view, "_timer")!; timer.Stop();
                foreach (var obstacle in ((List<Obstacle>)Field(view, "_obstacles")!).Where(o => o.Name == "Magical orb"))
                    Check(obstacle.Element is MagicOrbSprite, "named orb obstacles share the styled magical sprite");
                var prompt = (string)Field(view, "_prompt")!;
                double initialTarget = (double)Field(view, "_targetScreenX")!;
                Call(view, "AdvanceTrail", 3.0);
                Check((double)Field(view, "_targetScreenX")! == initialTarget, theme + " approach waits for first character attempt");
                var device = InputManager.Current.PrimaryKeyboardDevice;
                void Type(char c) => Call(view, "OnQuestText", null, new TextCompositionEventArgs(device, new TextComposition(InputManager.Current, view, c.ToString())) { RoutedEvent = TextCompositionManager.PreviewTextInputEvent });
                Type(prompt[0] == '~' ? '!' : '~');
                Check((int)Field(view, "_pos")! == 0 && (int)Field(view, "_attempts")! == 1, theme + " wrong input stays pending");
                Set(view, "_paused", true); Type(prompt[0]);
                Check((int)Field(view, "_attempts")! == 1, theme + " paused input ignored"); Set(view, "_paused", false);
                double startX = (double)Field(view, "_wolfX")!;
                Set(view, "_lastStamp", System.Diagnostics.Stopwatch.GetTimestamp() - System.Diagnostics.Stopwatch.Frequency);
                Call(view, "OnTick", null, EventArgs.Empty);
                Check((double)Field(view, "_wolfX")! == startX, theme + " waiting never advances the wolf");
                Check((double)Field(view, "_targetScreenX")! < initialTarget && (double)Field(view, "_sceneOffset")! > 0, theme + " obstacles approach from the right while scenery scrolls");
                Check(Canvas.GetLeft((UIElement)Field(view, "_wolf")!) == 120, theme + " camera keeps wolf on the left");
                var approach = (EncounterApproach)Field(view, "_approach")!;
                double remaining = approach.RemainingSeconds;
                Set(view, "_paused", true); Call(view, "AdvanceTrail", 5.0);
                Check(approach.RemainingSeconds == remaining, theme + " pause freezes encounter deadline");
                Set(view, "_paused", false); Set(view, "_suspended", true); Call(view, "AdvanceTrail", 5.0);
                Check(approach.RemainingSeconds == remaining, theme + " inactive window freezes encounter deadline");
                Set(view, "_suspended", false);
                Type(prompt[0]);
                int retainedPosition = (int)Field(view, "_pos")!;
                Call(view, "AdvanceTrail", approach.RemainingSeconds * .65);
                Render(view, "quest-approaching-" + theme);
                if (theme == "forest") Render(view, "quest-approaching-small", 850, 480, 144);
                Call(view, "AdvanceTrail", approach.RemainingSeconds + 1);
                Check((int)Field(view, "_closeCalls")! == 1 && (int)Field(view, "_pos")! == retainedPosition && (int)Field(view, "_points")! == 0, theme + " missed deadline safely retries without losing text or awarding points");
                Check((double)Field(view, "_targetScreenX")! == initialTarget, theme + " close call sends encounter back to the right");
                bool returned = false; view.RequestedMap += (_, _) => returned = true;
                var close = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
                close.Tick += (_, _) => { foreach (Window w in app.Windows.Cast<Window>().ToArray()) if (w is QuestResultDialog) w.Close(); };
                close.Start();
                int guard = 0;
                while (((string)Field(view, "_prompt")!).Length > 0 && guard++ < 60)
                {
                    prompt = (string)Field(view, "_prompt")!;
                    foreach (char c in prompt.Skip((int)Field(view, "_pos")!))
                    {
                        double before = (double)Field(view, "_wolfX")!;
                        Type(c);
                        var bubble = (TextBlock)Field(view, "_bubbleText")!;
                        int position = (int)Field(view, "_pos")!;
                        if (!(bool)Field(view, "_finished")! && position > 0 && bubble.Inlines.Count != ((string)Field(view, "_prompt")!).Length)
                            throw new Exception("Quest bubble must retain the full prompt until its challenge is complete");
                        if ((double)Field(view, "_wolfX")! <= before) throw new Exception("Every correct key must advance the wolf");
                    }
                }
                Check(guard < 60, theme + " every encounter can be cleared");
                Check(((Border)Field(view, "_bubble")!).Visibility == Visibility.Collapsed, theme + " final bubble disappears as a whole");
                Check(true, theme + " full bubble text stays visible during each challenge");
                Check((int)Field(view, "_rivalsScaredCount")! == 2, theme + " rivals counted exactly once");
                Check((int)Field(view, "_orbsScaredCount")! == 2, theme + " orb rewards counted");
                Check((int)Field(view, "_dodged")! == 5, theme + " all five obstacles cleared");
                close.Stop();
                Check((bool)Field(view, "_finished")! && (double)Field(view, "_wolfX")! == 920, theme + " final typed character finishes immediately");
                Check((int)Field(view, "_correct")! >= 100, theme + " quest contains at least 100 characters");
                Check(returned && ProgressStore.LoadOrCreate().QuestBest[(theme, 1)].Won, theme + " completion saved and returns to map");
                Render(view, "quest-cleared-" + theme);
            }
            var beginner = new QuestView(new ChildProgress(), "First Pawprints", 1, new QuestConfig { Obstacles = 4, RivalCount = 1, OrbCount = 1 }, "forest");
            var reducedQuest = new QuestView(new ChildProgress { ReducedMotion = true }, "First Pawprints", 2, new QuestConfig { Obstacles = 1, RivalCount = 0, OrbCount = 0 }, "forest");
            Set(reducedQuest, "_started", true);
            Call(reducedQuest, "AdvanceTrail", 5.0);
            Check((double)Field(reducedQuest, "_sceneOffset")! == 0 && (double)Field(reducedQuest, "_targetScreenX")! < 1030, "reduced motion removes decorative scrolling but retains essential approaching encounters");
            ((DispatcherTimer)Field(reducedQuest, "_timer")!).Stop();
            string allowed = QuestTextGenerator.KeysForRegion("First Pawprints")!;
            Check(((string)Field(beginner, "_prompt")!).All(allowed.Contains), "beginner active quest prompt uses learned keys");
            foreach (var obstacle in (List<Obstacle>)Field(beginner, "_obstacles")!) Check(obstacle.Prompt.All(allowed.Contains), "beginner obstacle restricted");
            foreach (var rival in (List<RivalWolf>)Field(beginner, "_rivals")!) Check(rival.Prompt.All(allowed.Contains), "beginner rival restricted");
            Render(beginner, "beginner-quest-small", 850, 480);
            ((DispatcherTimer)Field(beginner, "_timer")!).Stop();
            var shell = new MainWindow(new ChildProgress());
            var adminProgress = new ChildProgress { Name = "ADMIN" };
            Lesson? adminLesson = null;
            var adminMap = new MapView(shell, adminProgress, (l, _) => adminLesson = l);
            foreach (var item in CurriculumData.All)
                Check((bool)Call(adminMap, "IsUnlocked", item)!, "ADMIN can open lesson " + item.Id);
            Render(adminMap, "admin-world-map");
            var levelSelector = Visuals<ComboBox>(adminMap).Single();
            levelSelector.Text = "7";
            adminMap.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Check((string)Field(adminMap, "_testQuestLevel")! == "7", "ADMIN quest selector updates selected level");
            string? startedRegion = null; int startedLevel = 0;
            Set(adminMap, "_startQuestDirect", new Action<string, int, QuestConfig, string>((r, l, _, _) => { startedRegion = r; startedLevel = l; }));
            foreach (string region in CurriculumData.All.Select(l => l.Region).Distinct())
            {
                startedRegion = null;
                Call(adminMap, "StartQuest", region, "Quest");
                Check(startedRegion == region && startedLevel == 7, "ADMIN can test " + region + " at any selected level");
                var questButton = (Border)Call(adminMap, "MakeQuestButton", region, 0, "Quest", 0.0, 0.0, false)!;
                var challengeButton = (Border)Call(adminMap, "MakeChallengeButton", region, 0, "Challenge", 0.0, 0.0)!;
                Check(questButton.Focusable && challengeButton.Focusable, region + " ADMIN quest and challenge controls are enabled");
                Call(adminMap, "StartChallenge", region);
                Check(adminLesson.HasValue && adminLesson.Value.Region == region, "ADMIN can launch " + region + " typing challenge");
            }
            levelSelector.Text = "not a number";
            adminMap.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            startedRegion = null; Call(adminMap, "StartQuest", "Symbol Summit", "Quest");
            Check(startedRegion == null, "ADMIN invalid quest level does not launch");
            Call(adminMap, "StartQuest", "Symbol Summit", "Grand Finale");
            Check(adminLesson?.Title == "Grand Finale", "ADMIN can launch Grand Finale without earned completions");
            Check(adminProgress.CompletedLessons.Count == 0 && adminProgress.EarnedBadges.Length == 0, "ADMIN access never fabricates scores or badges");
            Call(adminMap, "OnQuests", null, new RoutedEventArgs());
            Render(adminMap, "admin-quest-picker");
            Check(Visuals<Button>(adminMap).Count(b => b.IsEnabled) == 9, "ADMIN quest picker enables all eight regions plus back");
            var ordinaryMap = new MapView(shell, new ChildProgress { Name = "Learner" }, (_, _) => { });
            Check(!(bool)Call(ordinaryMap, "IsUnlocked", CurriculumData.All.Last())!, "switching away from ADMIN restores lesson locks");
            bool ordinaryQuestStarted = false;
            Set(ordinaryMap, "_startQuestDirect", new Action<string, int, QuestConfig, string>((_, _, _, _) => ordinaryQuestStarted = true));
            Call(ordinaryMap, "StartQuest", "Symbol Summit", "Quest");
            Check(!ordinaryQuestStarted, "ordinary profile cannot bypass quest locks through launch handler");
            Call(ordinaryMap, "OnQuests", null, new RoutedEventArgs()); Render(ordinaryMap, "ordinary-quest-picker");
            Check(Visuals<Button>(ordinaryMap).Count(b => !b.IsEnabled) == 8, "ordinary quest picker keeps unfinished regions locked");
            Lesson? captured = null;
            var finaleProgress = new ChildProgress();
            var challengeMap = new MapView(shell, finaleProgress, (lesson, _) => captured = lesson);
            Call(challengeMap, "StartQuest", "Symbol Summit", "Grand Finale");
            Check(!captured.HasValue, "Grand Finale cannot open before completing all lessons");
            foreach (var completed in CurriculumData.All)
                finaleProgress.CompletedLessons[completed.Id] = new LessonResult(completed.Id, DateTime.Now, .9, 1, 10, 9);
            finaleProgress.CompletedLessons[1] = finaleProgress.CompletedLessons[1] with { Accuracy = .89 };
            Call(challengeMap, "StartQuest", "Symbol Summit", "Grand Finale");
            Check(!captured.HasValue, "Grand Finale stays locked if any lesson is below 90 percent");
            finaleProgress.CompletedLessons[1] = finaleProgress.CompletedLessons[1] with { Accuracy = .9 };
            Call(challengeMap, "StartQuest", "Symbol Summit", "Grand Finale");
            Check(captured.HasValue && captured.Value.Title == "Grand Finale" && captured.Value.Text.Contains('+'), "Grand Finale contains full keyboard text");
            Call(shell, "ShowLesson", captured!.Value, 1L);
            var contentField = typeof(MainWindow).GetField("MainContent", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
            var activeLesson = (LessonView)((ContentControl)contentField.GetValue(shell)!).Content;
            Check(((Lesson)Field(activeLesson, "_lesson")!).Text == captured.Value.Text, "custom challenge survives opening the lesson view");
            ((DispatcherTimer)Field(activeLesson, "_ticker")!).Stop();
            var map = new MapView(shell, new ChildProgress(), (_, _) => { });
            Render(map, "world-map"); Render(map, "world-map-150-percent", 1100, 600, 144);
            var lesson = new LessonView(shell, new ChildProgress(), CurriculumData.All.Last() with { Text = "A + b = 3. {Moon} [Pack] \\" + "Shift!", Title = "Keyboard verification" }, true);
            Render(lesson, "keyboard", 1100, 600);
            var keys = (Dictionary<string, Border>)Field(lesson, "_keyBorders")!;
            Check(keys.ContainsKey(" ") && keys.ContainsKey("Shift (left)") && keys.ContainsKey("Shift (right)"), "space and both Shift keys present");
            Call(lesson, "HighlightKey", '+');
            Check(keys["="].BorderThickness.Left == 3, "plus highlights physical equals key");
            Call(lesson, "SwapKeyLabel", keys["="], "=", true);
            Check(((TextBlock)((StackPanel)keys["="].Child).Children[^1]).Text == "+", "shift changes equals label to plus");
            Render(lesson, "keyboard-shift-symbol", 1100, 600, 144);
            var paused = (WolfTrails.Core.Scoring.LessonScorer)Field(lesson, "_scorer")!;
            paused.Pause(); Check(paused.Record('A').Attempts == 0, "lesson pause blocks attempts");
            ((DispatcherTimer)Field(lesson, "_ticker")!).Stop();
            var feedbackLesson = new LessonView(shell, new ChildProgress(), CurriculumData.All[0], false);
            Render(feedbackLesson, "beginner-keyboard", 1100, 680);
            var keyboard = (Dictionary<string, Border>)Field(feedbackLesson, "_keyBorders")!;
            var inputDevice = InputManager.Current.PrimaryKeyboardDevice;
            void Input(char c) => Call(feedbackLesson, "OnTextInput", null, new TextCompositionEventArgs(inputDevice, new TextComposition(InputManager.Current, feedbackLesson, c.ToString())) { RoutedEvent = TextCompositionManager.PreviewTextInputEvent });
            Input('x');
            Check(((SolidColorBrush)keyboard["x"].Background).Color == Colors.LightCoral, "incorrect pressed key flashes red");
            Input('f');
            var completedCharacter = (TextBlock)((List<UIElement>)Field(feedbackLesson, "_chars")!)[0];
            Check(completedCharacter.Visibility == Visibility.Visible && completedCharacter.Text == "f", "badge lesson keeps completed character visible");
            Check(((SolidColorBrush)completedCharacter.Foreground).Color == Color.FromRgb(0x6B, 0x8F, 0x5E), "badge lesson marks completed character green");
            Render(feedbackLesson, "badge-completed-character", 1100, 680);
            Check(((SolidColorBrush)keyboard["f"].Background).Color == Colors.LightGreen, "correct pressed key flashes green");
            Thread.Sleep(450); Call(feedbackLesson, "OnTick", null, EventArgs.Empty);
            Check(((SolidColorBrush)keyboard["x"].Background).Color == Colors.White, "pressed key feedback clears after 400ms");
            ((DispatcherTimer)Field(feedbackLesson, "_ticker")!).Stop();
            Render(new ProfilesView(_ => { }), "profiles", 850, 480);
            Console.WriteLine("All WPF smoke checks passed.");
            app.Shutdown(); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
