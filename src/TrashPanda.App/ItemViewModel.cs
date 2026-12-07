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
    public string BandText => TrashPanda.Core.Localization.Localizer.Band(Item.Band.ToString());
    public string SourceText => TrashPanda.Core.Localization.Localizer.Source(Item.SourceId);
    public IBrush BandBrush => Ui.BandBrush(Item.Band.ToString());
    public string Source => Item.SourceId;
    public string Category => Item.Category.ToString();
    public long SizeBytes => Item.SizeBytes;
    public string Size => FormatBytes(Item.SizeBytes);
    public string Path => Item.Path;
    public TrashPanda.Core.KnownJunk.Explanation Explain(string lang) => TrashPanda.Core.KnownJunk.ItemExplainer.For(Item, lang);
    public string Reasons => TrashPanda.Core.Localization.ReasonLocalizer.Join(Item.Reasons, TrashPanda.Core.Localization.Localizer.CurrentLanguage);

    /// <summary>
    /// Number and unit, wrapped in left-to-right marks so right-to-left layouts (Arabic) keep "48.8 KB"
    /// in reading order instead of showing "KB 48.8".
    /// </summary>
    public static string FormatBytes(long bytes) => Ltr(bytes switch
    {
        >= 1L << 30 => $"{bytes / (double)(1L << 30):F1} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):F1} MB",
        >= 1L << 10 => $"{bytes / (double)(1L << 10):F1} KB",
        _ => $"{bytes} B",
    });

    /// <summary>Keeps a mixed number/Latin string in one left-to-right run inside RTL text.</summary>
    public static string Ltr(string text) => "\u200E" + text + "\u200E";

    public event PropertyChangedEventHandler? PropertyChanged;
}
