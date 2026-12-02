using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace WolfTrails.App.Views;

// Original vector artwork, entirely local.
public sealed class WolfSprite : Border
{
    private readonly RotateTransform _tail = new(-12, 50, 53);
    private readonly RotateTransform _head = new(0, 128, 48);
    private readonly List<RotateTransform> _legs = new();
    public WolfSprite(double size = 110)
    {
        Width = size; Height = size * 110 / 180; Background = Brushes.Transparent;
        var art = new Canvas { Width = 180, Height = 110 };
        var dark = new SolidColorBrush(Color.FromRgb(71, 89, 109));
        var fur = new SolidColorBrush(Color.FromRgb(119, 145, 165));
        var light = new SolidColorBrush(Color.FromRgb(224, 232, 224));
        void Shape(string geometry, Brush fill, Transform? transform = null)
            => art.Children.Add(new Path { Data = Geometry.Parse(geometry), Fill = fill, Stroke = dark, StrokeThickness = 1.2, StrokeLineJoin = PenLineJoin.Round, RenderTransform = transform ?? Transform.Identity });
        Shape("M 53,49 Q 29,36 8,55 L 20,54 13,63 Q 39,77 61,64 Z", fur, _tail);
        for (int i = 0; i < 4; i++)
        {
            double x = i < 2 ? 65 + i * 10 : 111 + (i - 2) * 10;
            var leg = new RotateTransform(0, x, 67); _legs.Add(leg);
            Shape($"M {x},64 L {x+9},66 {x+6},91 Q {x+18},91 {x+15},98 L {x-1},98 Z", i % 2 == 0 ? dark : fur, leg);
        }
        Shape("M 47,54 C 47,30 104,28 124,43 L 135,62 Q 112,81 67,73 L 53,78 57,67 Z", fur);
        Shape("M 114,42 L 129,27 142,37 143,61 133,70 121,67 125,59 Z", light);
        Shape("M 122,45 L 119,16 133,28 144,9 151,32 166,43 178,49 166,61 142,65 129,58 Z", fur, _head);
        Shape("M 125,23 L 127,35 132,31 Z M 144,18 L 143,34 149,32 Z", new SolidColorBrush(Color.FromRgb(200, 171, 171)), _head);
        Shape("M 149,46 Q 160,47 174,50 L 165,58 146,58 Z", light, _head);
        Shape("M 171,47 L 179,49 175,54 170,52 Z", dark, _head);
        Shape("M 146,39 Q 151,35 154,40 Q 151,44 146,41 Z", Brushes.White, _head);
        var eye = new Ellipse { Width = 3.5, Height = 4.5, Fill = Brushes.MidnightBlue };
        Canvas.SetLeft(eye, 150); Canvas.SetTop(eye, 37); art.Children.Add(eye);
        Shape("M 123,60 L 133,66 131,71 120,65 Z", new SolidColorBrush(Color.FromRgb(206, 159, 68)));
        Child = new Viewbox { Child = art, Stretch = Stretch.Uniform };
        Unloaded += (_, _) => Stop();
    }

    public void Walk(bool reduceMotion)
    {
        if (reduceMotion) return;
        _tail.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-12, 12, TimeSpan.FromMilliseconds(350)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        for (int i = 0; i < _legs.Count; i++)
            _legs[i].BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(i % 2 == 0 ? -16 : 16, i % 2 == 0 ? 16 : -16, TimeSpan.FromMilliseconds(230)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
    }

    public void Howl(bool reduceMotion)
    {
        if (reduceMotion) return;
        _head.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, -22, TimeSpan.FromMilliseconds(280)) { AutoReverse = true });
    }

    public void Stop()
    {
        _tail.BeginAnimation(RotateTransform.AngleProperty, null);
        foreach (var leg in _legs) leg.BeginAnimation(RotateTransform.AngleProperty, null);
    }

    public void Settle(string theme, bool reducedMotion)
    {
        Stop();
        if (theme == "frozen" || theme == "forest")
        {
            RenderTransformOrigin = new Point(.5, 1);
            RenderTransform = new ScaleTransform(1, .65);
            _head.Angle = 12;
        }
        else if (theme == "desert")
        {
            _head.Angle = 24;
            if (!reducedMotion) _head.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(18, 30, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        }
        else Howl(reducedMotion);
    }
}
