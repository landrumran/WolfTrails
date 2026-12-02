using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace WolfTrails.App.Views;

public abstract class CompletionDialog : Window
{
    public Button ContinueButton { get; private set; } = null!;
    public Button? ForestButton { get; private set; }
    public bool RetryRequested { get; private set; }

    protected void BuildCard(UIElement body, string heading, bool allowRetry = false)
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.Height;
        MaxWidth = Math.Max(300, SystemParameters.WorkArea.Width - 32);
        MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 32);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Height = double.NaN;
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var header = new Border { Background = new SolidColorBrush(Color.FromRgb(46, 74, 59)), CornerRadius = new CornerRadius(20, 20, 0, 0), Padding = new Thickness(22, 16, 22, 16) };
        var title = new StackPanel { Orientation = Orientation.Horizontal };
        title.Children.Add(new WolfBadge { Width = 48, Height = 48, Margin = new Thickness(0, 0, 14, 0) });
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = "WOLF TRAILS", FontSize = 11, Foreground = Brushes.LightGoldenrodYellow });
        text.Children.Add(new TextBlock { Text = heading, FontSize = 24, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        title.Children.Add(text); header.Child = title;
        header.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 1) DragMove(); };
        root.Children.Add(header);
        var scroll = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = Math.Max(100, SystemParameters.WorkArea.Height - (allowRetry ? 350 : 290)) };
        Grid.SetRow(scroll, 1); root.Children.Add(scroll);
        ContinueButton = new Button { Content = "Back to the forest", IsDefault = true, IsCancel = true, FontSize = 17, FontWeight = FontWeights.SemiBold, Padding = new Thickness(28, 12, 28, 12), MinHeight = 48, Background = new SolidColorBrush(Color.FromRgb(46, 91, 61)), Foreground = Brushes.White, BorderBrush = Brushes.Goldenrod, BorderThickness = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Center };
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center); content.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(content);
        ContinueButton.Template = new ControlTemplate(typeof(Button)) { VisualTree = border };
        if (allowRetry)
        {
            ContinueButton.Content = "Try again";
            ContinueButton.IsCancel = false;
        }
        ContinueButton.Click += (_, _) => { RetryRequested = allowRetry; Close(); };
        var footer = new StackPanel { Margin = new Thickness(24, 0, 24, 22) };
        footer.Children.Add(ContinueButton);
        if (allowRetry)
        {
            ForestButton = new Button {
                Content = "Back to the forest", IsCancel = true,
                FontSize = 16, Padding = new Thickness(20, 10, 20, 10), MinHeight = 44,
                Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Center,
                Background = Brushes.White, Foreground = Brushes.DarkSlateGray,
                BorderBrush = Brushes.DarkSeaGreen, BorderThickness = new Thickness(1),
                Template = ContinueButton.Template
            };
            ForestButton.Click += (_, _) => Close();
            footer.Children.Add(ForestButton);
            KeyDown += (_, e) => {
                if (e.Key != Key.Escape) return;
                e.Handled = true;
                Close();
            };
        }
        footer.Children.Add(new TextBlock { Text = allowRetry ? "Press Enter to try again" : "Press Enter to continue", FontSize = 13, Foreground = Brushes.DarkSlateGray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) });
        Grid.SetRow(footer, 2); root.Children.Add(footer);
        Content = new Border { Child = root, Background = new SolidColorBrush(Color.FromRgb(247, 251, 245)), CornerRadius = new CornerRadius(20), BorderBrush = new SolidColorBrush(Color.FromRgb(126, 158, 128)), BorderThickness = new Thickness(1), Margin = new Thickness(12), Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Opacity = .25 } };
        Loaded += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => { Activate(); ContinueButton.Focus(); Keyboard.Focus(ContinueButton); }));
    }
}
