using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WolfTrails.App.Views;

public sealed class FreePracticeView : UserControl
{
    public FreePracticeView(Action back, Action challenge)
    {
        var grid = new Grid { Margin = new Thickness(24) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var header = new StackPanel();
        header.Children.Add(new TextBlock { Text = "Free Practice — Write your own adventure", FontSize = 24, FontWeight = FontWeights.Bold });
        header.Children.Add(new TextBlock { Text = "Type anything: words, numbers, spaces, capitals, and symbols. You can edit freely. Your writing stays on this screen until you leave.", TextWrapping = TextWrapping.Wrap, FontSize = 16, Margin = new Thickness(0, 10, 0, 14) });
        grid.Children.Add(header);
        var editor = new TextBox { AcceptsReturn = true, AcceptsTab = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontFamily = new FontFamily("Consolas"), FontSize = 28, Padding = new Thickness(18) };
        Grid.SetRow(editor, 1); grid.Children.Add(editor);
        var footer = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        var stats = new TextBlock { Text = "Characters typed: 0    WPM: 0    Accuracy: free writing", FontSize = 16 };
        footer.Children.Add(stats);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        var map = new Button { Content = "Back to Map", Padding = new Thickness(14, 8, 14, 8) };
        map.Click += (_, _) => back();
        var guided = new Button { Content = "Random full keyboard challenge", Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(12, 0, 0, 0) };
        guided.Click += (_, _) => challenge();
        buttons.Children.Add(map); buttons.Children.Add(guided); footer.Children.Add(buttons);
        Grid.SetRow(footer, 2); grid.Children.Add(footer); Content = grid;
        int attempts = 0; double active = 0; long stamp = Stopwatch.GetTimestamp(); bool started = false;
        editor.PreviewKeyDown += (_, e) => { if (e.IsRepeat) e.Handled = true; };
        editor.PreviewTextInput += (_, e) => { if (!started) { started = true; stamp = Stopwatch.GetTimestamp(); } attempts += e.Text.Length; };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += (_, _) => {
            long now = Stopwatch.GetTimestamp();
            if (started && editor.IsKeyboardFocusWithin && Window.GetWindow(this)?.IsActive == true) active += Stopwatch.GetElapsedTime(stamp, now).TotalSeconds;
            stamp = now;
            stats.Text = $"Characters typed: {attempts}    WPM: {(active > 0 ? attempts / 5.0 / (active / 60) : 0):0}    Accuracy: free writing";
        };
        Loaded += (_, _) => { editor.Focus(); stamp = Stopwatch.GetTimestamp(); timer.Start(); };
        Unloaded += (_, _) => timer.Stop();
    }
}
