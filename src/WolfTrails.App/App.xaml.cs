using System.Windows;

namespace WolfTrails.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var progress = WolfTrails.Core.Progress.ProgressStore.LoadOrCreate();
        MainWindow = new MainWindow(progress);
        ((MainWindow)MainWindow).ShowProfiles();
        MainWindow.Show();
    }
}
