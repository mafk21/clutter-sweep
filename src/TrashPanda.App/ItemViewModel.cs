using System.ComponentModel;
using Avalonia.Media;
using TrashPanda.Core.Models;

namespace TrashPanda.App;

/// <summary>One master-list row: the engine item plus its checkbox state.</summary>
public sealed class ItemViewModel : INotifyPropertyChanged
{
    private bool _isSelected;

    public required ClutterItem Item { get; init; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }
    }

    public int Score => Item.Score;
    public string Band => Item.Band.ToString();
    public IBrush BandBrush => Ui.BandBrush(Item.Band.ToString());
    public string Source => Item.SourceId;
    public string Category => Item.Category.ToString();
    public long SizeBytes => Item.SizeBytes;
    public string Size => FormatBytes(Item.SizeBytes);
    public string Path => Item.Path;
    public string Reasons => string.Join("; ", Item.Reasons);

    public static string FormatBytes(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (double)(1L << 30):F1} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):F1} MB",
        >= 1L << 10 => $"{bytes / (double)(1L << 10):F1} KB",
        _ => $"{bytes} B",
    };

    public event PropertyChangedEventHandler? PropertyChanged;
}
