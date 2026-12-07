using System.Windows.Controls;
using System.Windows.Media;
using ClutterSweep.Core.Models;
using ClutterSweep.Core.Treemap;

namespace ClutterSweep.App;

public partial class TreemapWindow : System.Windows.Window
{
    private readonly IReadOnlyList<ClutterItem> _items;

    public TreemapWindow(IReadOnlyList<ClutterItem> items)
    {
        InitializeComponent();
        _items = items;
        Loaded += (_, _) => Render();
    }

    private void Map_SizeChanged(object sender, System.Windows.SizeChangedEventArgs e)
    {
        Render();
    }

    private void Render()
    {
        Map.Children.Clear();
        var width = Map.ActualWidth;
        var height = Map.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        foreach (var slice in TreemapBuilder.Build(_items, width, height))
        {
            var rect = new System.Windows.Shapes.Rectangle
            {
                Width = Math.Max(slice.Width - 2, 1),
                Height = Math.Max(slice.Height - 2, 1),
                Fill = new SolidColorBrush(ColorFor(slice.Band)),
                ToolTip = $"{slice.Label}\n{slice.Path}\n{ItemViewModel.FormatBytes(slice.SizeBytes)}",
            };
            Canvas.SetLeft(rect, slice.X);
            Canvas.SetTop(rect, slice.Y);
            Map.Children.Add(rect);

            if (slice.Width > 90 && slice.Height > 24)
            {
                var label = new TextBlock
                {
                    Text = slice.Label,
                    Foreground = Brushes.White,
                    FontSize = 11,
                    MaxWidth = slice.Width - 10,
                    TextTrimming = System.Windows.TextTrimming.CharacterEllipsis,
                };
                Canvas.SetLeft(label, slice.X + 5);
                Canvas.SetTop(label, slice.Y + 4);
                Map.Children.Add(label);
            }
        }
    }

    private static Color ColorFor(SafetyBand band) => band switch
    {
        SafetyBand.VerySafe => (Color)ColorConverter.ConvertFromString("#2F8F83"),
        SafetyBand.Safe => (Color)ColorConverter.ConvertFromString("#3B6EA5"),
        SafetyBand.Caution => (Color)ColorConverter.ConvertFromString("#D97B29"),
        _ => (Color)ColorConverter.ConvertFromString("#C0532F"),
    };
}
