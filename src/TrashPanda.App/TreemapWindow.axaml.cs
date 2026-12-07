using Avalonia.Controls;
using Avalonia.Media;
using TrashPanda.Core.Localization;
using TrashPanda.Core.Models;
using TrashPanda.Core.Treemap;

namespace TrashPanda.App;

public partial class TreemapWindow : Window
{
    private readonly IReadOnlyList<ClutterItem> _items;

    public TreemapWindow() : this(Array.Empty<ClutterItem>())
    {
    }

    public TreemapWindow(IReadOnlyList<ClutterItem> items)
    {
        InitializeComponent();
        Ui.Setup(this);
        _items = items;
        Title = Localizer.T("treemap");
        HelpText.Text = Localizer.T("treemap.help");
        Map.SizeChanged += (_, _) => Render();
        Opened += (_, _) => Render();
    }

    private void Render()
    {
        Map.Children.Clear();
        var width = Map.Bounds.Width;
        var height = Map.Bounds.Height;
        if (width <= 0 || height <= 0)
        {
            return;
        }
        foreach (var slice in TreemapBuilder.Build(_items, width, height))
        {
            var block = new Border
            {
                Width = Math.Max(slice.Width - 3, 1),
                Height = Math.Max(slice.Height - 3, 1),
                Background = Ui.BandBrush(slice.Band.ToString()),
                CornerRadius = new Avalonia.CornerRadius(8),
                Child = slice.Width > 90 && slice.Height > 28
                    ? new TextBlock { Text = slice.Label, Foreground = Brushes.White, FontSize = 11, Margin = new Avalonia.Thickness(8, 6), TextTrimming = TextTrimming.CharacterEllipsis }
                    : null,
            };
            ToolTip.SetTip(block, $"{slice.Label}\n{slice.Path}\n{ItemViewModel.FormatBytes(slice.SizeBytes)}");
            Canvas.SetLeft(block, slice.X + 1);
            Canvas.SetTop(block, slice.Y + 1);
            Map.Children.Add(block);
        }
    }
}
