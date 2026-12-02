using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WolfTrails.App.Views;

/// <summary>Local vector artwork; motion is driven by the quest clock so pause is respected.</summary>
public sealed class MagicOrbSprite : Canvas
{
    private readonly Ellipse _halo;
    private readonly RotateTransform _orbit = new();
    private readonly List<(FrameworkElement star, double angle)> _stars = new();

    public MagicOrbSprite(string theme)
    {
        Width = Height = 88;
        IsHitTestVisible = false;
        var (dark, bright, light) = theme switch
        {
            "frozen" => ("#336BA7", "#8AE8FF", "#F0FFFF"),
            "desert" => ("#A64D83", "#FFC56B", "#FFF7D6"),
            "ruins" => ("#6744A3", "#C8A6FF", "#F8EEFF"),
            _ => ("#246D82", "#6AE8D2", "#EAFFF4")
        };
        Color Tone(string hex) => (Color)ColorConverter.ConvertFromString(hex);
        var deep = Tone(dark); var glow = Tone(bright); var shine = Tone(light);
        Ellipse Circle(double size, double x, double y, Brush fill, Brush? stroke = null, double thickness = 1)
        {
            var circle = new Ellipse { Width = size, Height = size, Fill = fill, Stroke = stroke, StrokeThickness = thickness };
            SetLeft(circle, x); SetTop(circle, y); Children.Add(circle); return circle;
        }
        _halo = Circle(88, 0, 0, new RadialGradientBrush(new GradientStopCollection {
            new(Color.FromArgb(155, glow.R, glow.G, glow.B), 0),
            new(Color.FromArgb(75, glow.R, glow.G, glow.B), .48),
            new(Color.FromArgb(0, glow.R, glow.G, glow.B), 1)
        }));
        var orbit = new Canvas { Width = 88, Height = 88, RenderTransform = _orbit };
        _orbit.CenterX = _orbit.CenterY = 44;
        var ring = new Ellipse {
            Width = 76, Height = 34, Stroke = new SolidColorBrush(glow), StrokeThickness = 1.8,
            StrokeDashArray = new DoubleCollection { 9, 3, 2, 3 },
            RenderTransform = new RotateTransform(-28, 38, 17), Opacity = .85
        };
        SetLeft(ring, 6); SetTop(ring, 27); orbit.Children.Add(ring); Children.Add(orbit);
        Circle(49, 19.5, 19.5, new RadialGradientBrush(new GradientStopCollection {
            new(shine, 0), new(glow, .38), new(deep, 1)
        }) { Center = new Point(.32, .28), GradientOrigin = new Point(.28, .24), RadiusX = .8, RadiusY = .8 }, new SolidColorBrush(deep), 1.5);
        Circle(43, 22.5, 22.5, Brushes.Transparent, new SolidColorBrush(Color.FromArgb(170, shine.R, shine.G, shine.B)), 1);
        Children.Add(new System.Windows.Shapes.Path {
            Data = Geometry.Parse("M 54,29 C 29,22 25,48 44,56 C 60,63 66,40 51,36 C 39,32 34,47 45,49 C 51,50 54,44 48,42"),
            Stroke = new SolidColorBrush(shine), StrokeThickness = 2.1, StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round, Opacity = .88
        });
        var reflection = new Ellipse { Width = 16, Height = 7, Fill = Brushes.White, Opacity = .72, RenderTransform = new RotateTransform(-35, 8, 3.5) };
        SetLeft(reflection, 28); SetTop(reflection, 27); Children.Add(reflection);
        for (int i = 0; i < 6; i++)
        {
            double size = i % 2 == 0 ? 10 : 6;
            var star = new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 5,0 Q 5.8,4.2 10,5 Q 5.8,5.8 5,10 Q 4.2,5.8 0,5 Q 4.2,4.2 5,0 Z"),
                Width = size, Height = size, Stretch = Stretch.Fill, Fill = new SolidColorBrush(shine),
                Stroke = new SolidColorBrush(glow), StrokeThickness = .6
            };
            Children.Add(star); _stars.Add((star, i * Math.PI / 3));
        }
        UpdateAppearance(0, true);
    }

    public void UpdateAppearance(double phase, bool reducedMotion)
    {
        double motion = reducedMotion ? 0 : phase;
        _halo.Opacity = reducedMotion ? .8 : .78 + Math.Sin(motion * 1.4) * .14;
        _orbit.Angle = motion * 14;
        foreach (var (star, angle) in _stars)
        {
            double turn = angle + motion * .22;
            SetLeft(star, 44 + Math.Cos(turn) * 35 - star.Width / 2);
            SetTop(star, 44 + Math.Sin(turn) * 31 - star.Height / 2);
            star.Opacity = reducedMotion ? .9 : .6 + .35 * (1 + Math.Sin(motion * 1.8 + angle)) / 2;
        }
    }
}
