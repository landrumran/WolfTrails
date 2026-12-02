using System.Windows;
using WolfTrails.Core;
using WolfTrails.Core.Progress;
using WolfTrails.App.Views;

namespace WolfTrails.App;

public partial class MainWindow : Window
{
    private ChildProgress _progress;

    public MainWindow(ChildProgress progress)
    {
        _progress = progress;
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        MainContent.Content = new MapView(this, _progress, ShowLesson);
    }

    public void ShowProfiles()
    {
        MainContent.Content = new ProfilesView(profile => { _progress = profile; ShowMap(); });
        SubtitleText.Text = "Choose your adventurer";
        StatusText.Text = "Profiles stay on this computer. No password or internet needed.";
    }

    private void ShowLesson(Lesson lesson, long attempt)
    {
        var toShow = lesson;
        var practice = attempt > 0;
        MainContent.Content = new LessonView(this, _progress, toShow, practice);
        StatusText.Text = attempt > 0
            ? $"Practice — Lesson {lesson.Id}: {lesson.Title}"
            : $"Lesson {lesson.Id} — {lesson.Title}";
    }

    public void RestartLesson(Lesson lesson, bool practiceOnly)
    {
        ShowLesson(lesson, practiceOnly ? 1L : 0L);
    }

    public void RefreshMap()
    {
        if (MainContent.Content is MapView map)
        {
            MainContent.Content = new MapView(this, _progress, ShowLesson);
        }
    }

    public void UpdateStatus(string message)
    {
        StatusText.Text = message;
    }

    public void ShowMap()
    {
        MainContent.Content = new MapView(this, _progress, ShowLesson);
        SubtitleText.Text = $"{_progress.Name}’s adventure";
        StatusText.Text = "The world map is ready.";
    }
}
