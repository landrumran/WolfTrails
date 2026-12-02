using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WolfTrails.App.Views;

// Original crisp vector portrait, shared by the header and completion cards.
public sealed class WolfBadge : Border
{
    public WolfBadge()
    {
        Width = 56; Height = 56;
        var art = new Canvas { Width = 100, Height = 100 };
        var outline = new SolidColorBrush(Color.FromRgb(43, 65, 77));
        void Shape(string geometry, string color)
            => art.Children.Add(new Path { Data = Geometry.Parse(geometry), Fill = (Brush)new BrushConverter().ConvertFromString(color)!, Stroke = outline, StrokeThickness = 1.4, StrokeLineJoin = PenLineJoin.Round });
        art.Children.Add(new Ellipse { Width = 98, Height = 98, Fill = new SolidColorBrush(Color.FromRgb(79, 112, 98)) });
        Shape("M 17,47 L 14,9 Q 29,13 38,29 L 62,29 Q 73,12 86,9 L 83,48 91,65 80,65 83,74 69,77 50,94 31,77 17,74 20,65 9,65 Z", "#8EA6B7");
        Shape("M 21,19 L 24,42 34,32 Z M 79,19 L 66,32 76,42 Z", "#CFADAD");
        Shape("M 21,49 Q 30,38 42,48 L 50,66 58,48 Q 70,38 79,49 L 72,66 59,79 50,86 41,79 28,66 Z", "#EAF0E8");
        Shape("M 38,45 L 45,38 50,45 55,38 62,45 56,59 50,65 44,59 Z", "#8EA6B7");
        Shape("M 29,49 Q 35,44 41,49 Q 37,57 31,54 Z M 59,49 Q 65,44 71,49 L 69,54 Q 63,57 59,49 Z", "#F8D77D");
        Shape("M 35,48 L 38,49 37,54 34,53 Z M 62,49 L 65,48 66,53 63,54 Z", "#263C4A");
        Shape("M 39,67 Q 50,60 61,67 L 50,76 Z", "#2B414D");
        var smile = new Path { Data = Geometry.Parse("M 50,76 L 50,80 M 40,79 Q 50,86 60,79"), Stroke = outline, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        art.Children.Add(smile);
        Child = new Viewbox { Child = art, Stretch = Stretch.Uniform };
        System.Windows.Automation.AutomationProperties.SetName(this, "Friendly wolf portrait");
    }
}
