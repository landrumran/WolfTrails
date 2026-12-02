using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WolfTrails.Core.Progress;

namespace WolfTrails.App.Views;

public sealed class ProfilesView : UserControl
{
    public ProfilesView(Action<ChildProgress> choose)
    {
        var panel = new StackPanel { Margin = new Thickness(28), MaxWidth = 650, HorizontalAlignment = HorizontalAlignment.Center };
        panel.Children.Add(new TextBlock { Text = "Who is exploring today?", FontSize = 30, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 16) });
        panel.Children.Add(new TextBlock { Text = "Choose your name, or make a new local adventurer. Everyone has their own progress and rewards.", TextWrapping = TextWrapping.Wrap, FontSize = 17, Margin = new Thickness(0, 0, 0, 16) });
        foreach (var profile in ProgressStore.Profiles())
        {
            var button = new Button { Content = profile.IsTestProfile ? $"{profile.Name} — test profile, all trails unlocked" : $"{profile.Name} — {profile.CompletedLessons.Count}/40 lessons", Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 4, 0, 4), FontSize = 19, HorizontalContentAlignment = HorizontalAlignment.Left };
            button.Click += (_, _) => choose(ProgressStore.LoadProfile(profile.ProfileId));
            panel.Children.Add(button);
        }
        panel.Children.Add(new TextBlock { Text = "New adventurer’s name", FontSize = 17, Margin = new Thickness(0, 24, 0, 8) });
        var name = new TextBox { MaxLength = 40, FontSize = 22, Padding = new Thickness(8) };
        AutomationPropertiesHelper(name);
        panel.Children.Add(name);
        var error = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };
        var create = new Button { Content = "Create adventurer & start", Padding = new Thickness(16, 12, 16, 12), FontSize = 18, Margin = new Thickness(0, 12, 0, 8) };
        create.Click += (_, _) => {
            try { choose(ProgressStore.CreateProfile(name.Text)); }
            catch (ArgumentException ex) { error.Text = ex.Message; name.Focus(); }
        };
        panel.Children.Add(create); panel.Children.Add(error);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }
    private static void AutomationPropertiesHelper(TextBox box) => System.Windows.Automation.AutomationProperties.SetName(box, "New adventurer name");
}
