using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using TrashPanda.Core;
using TrashPanda.Core.Batch;
using TrashPanda.Core.DiskMap;
using TrashPanda.Core.Localization;
using TrashPanda.Core.Models;
using TrashPanda.Core.Treemap;

namespace TrashPanda.App;

/// <summary>One row of the folder list next to the map.</summary>
public sealed class DiskRow
{
    public required DiskNode Node { get; init; }
    public ClutterItem? Rating { get; init; }
    public string Name => Node.Name + (Node.IsDirectory && !Node.IsSynthetic ? System.IO.Path.DirectorySeparatorChar : string.Empty);
    public string Size => ItemViewModel.FormatBytes(Node.SizeBytes);
    public string Share => ItemViewModel.Ltr($"{Node.ShareOfParent * 100:F0}%");
    public bool IsRated => Rating is not null;
    public string BandText => Rating is null ? string.Empty : Localizer.Band(Rating.Band.ToString());
    public IBrush BandBrush => Rating is null ? Brushes.Gray : Ui.BandBrush(Rating.Band.ToString());
}

/// <summary>
/// Where did my space go: scan a folder, see it as blocks, double-click to go deeper, pick things and clean them.
/// Cleaning goes through the same confirmation popup and staging as everything else. Nothing is cleaned from here
/// without that popup, and unrated items always raise its warning.
/// </summary>
public partial class DiskMapWindow : Window
{
    private static readonly IBrush UnratedDir = new SolidColorBrush(Color.Parse("#D9D4C4"));
    private static readonly IBrush UnratedFile = new SolidColorBrush(Color.Parse("#E9E5D9"));
    private static readonly IBrush Ink = new SolidColorBrush(Color.Parse("#1E2B2B"));

    private readonly IReadOnlyDictionary<string, ClutterItem> _byPath;
    private readonly string _stagingRoot;
    private readonly ObservableCollection<DiskRow> _rows = new();
    private readonly List<string> _roots;
    private CancellationTokenSource? _cts;
    private DiskNode? _root;
    private DiskNode? _current;
    private string _statusKind = string.Empty;
    private long _filesSoFar;
    private bool _syncingSelection;

    /// <summary>Paths that were actually moved or deleted from this window, so the main list can drop them.</summary>
    public HashSet<string> CleanedPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    public DiskMapWindow() : this(Array.Empty<ClutterItem>(), StagingManager.DefaultRoot(), null)
    {
    }

    public DiskMapWindow(IReadOnlyList<ClutterItem> items, string stagingRoot, string? initialRoot)
    {
        InitializeComponent();
        Ui.Setup(this);
        _byPath = DiskMapSafety.Index(items);
        _stagingRoot = stagingRoot;
        _roots = new[] { initialRoot, KnownFolders.UserProfile() }
            .Concat(KnownFolders.DefaultScanRoots())
            .Where(r => !string.IsNullOrEmpty(r) && Directory.Exists(r))
            .Select(r => r!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var root in _roots)
        {
            RootPicker.Items.Add(new ComboBoxItem { Content = root, FlowDirection = Avalonia.Media.FlowDirection.LeftToRight });
        }
        RootPicker.SelectedIndex = 0;
        Rows.ItemsSource = _rows;
        ApplyLanguage();

        ScanButton.Click += (_, _) => StartScan();
        UpButton.Click += (_, _) => GoUp();
        OpenButton.Click += (_, _) => OpenSelected();
        CleanButton.Click += async (_, _) => await CleanSelectedAsync();
        Rows.SelectionChanged += (_, _) => OnRowsSelectionChanged();
        Rows.DoubleTapped += (_, _) => OpenSelected();
        Map.SizeChanged += (_, _) => RenderMap();
        Opened += (_, _) => StartScan();
        Closing += (_, _) => _cts?.Cancel();
    }

    private void ApplyLanguage()
    {
        Title = Localizer.T("diskmap.title");
        FolderLabel.Text = Localizer.T("diskmap.folder");
        ScanButton.Content = Localizer.T("diskmap.scan");
        UpButton.Content = Localizer.T("diskmap.up");
        OpenButton.Content = Localizer.T("diskmap.open");
        CleanButton.Content = Localizer.T("diskmap.stage");
        HelpText.Text = Localizer.T("diskmap.help");
        Rows.Columns[0].Header = Localizer.T("col.name");
        Rows.Columns[1].Header = Localizer.T("col.size");
        Rows.Columns[2].Header = Localizer.T("col.share");
    }

    private async void StartScan()
    {
        if (RootPicker.SelectedIndex < 0)
        {
            return;
        }
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();
        var path = _roots[RootPicker.SelectedIndex];
        ScanButton.IsEnabled = false;
        _statusKind = "scanning";
        _filesSoFar = 0;
        StatusText.Text = Localizer.F("diskmap.scanning", 0);
        var progress = new Progress<long>(n =>
        {
            _filesSoFar = n;
            if (_statusKind == "scanning")
            {
                StatusText.Text = Localizer.F("diskmap.scanning", n);
            }
        });
        try
        {
            var root = await Task.Run(() => DiskScanner.Scan(path, progress, cts.Token), cts.Token);
            if (cts.IsCancellationRequested)
            {
                return;
            }
            _root = root;
            _statusKind = "done";
            ShowFolder(root);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (_cts == cts)
            {
                ScanButton.IsEnabled = true;
            }
        }
    }

    private void ShowFolder(DiskNode folder)
    {
        _current = folder;
        CrumbText.Text = folder.Path;
        UpButton.IsEnabled = folder.Parent is not null;
        _syncingSelection = true;
        _rows.Clear();
        foreach (var child in folder.Children)
        {
            _rows.Add(new DiskRow { Node = child, Rating = DiskMapSafety.Match(child, _byPath) });
        }
        _syncingSelection = false;
        StatusText.Text = _statusKind == "scanning"
            ? StatusText.Text
            : (folder.Children.Count == 0
                ? Localizer.T("diskmap.empty")
                : Localizer.F("diskmap.done", ItemViewModel.FormatBytes(folder.SizeBytes), ItemViewModel.Ltr(folder.FileCount.ToString("N0"))));
        OnRowsSelectionChanged();
        RenderMap();
    }

    private void GoUp()
    {
        if (_current?.Parent is { } parent)
        {
            ShowFolder(parent);
        }
    }

    private IReadOnlyList<DiskRow> SelectedRows() => Rows.SelectedItems.Cast<DiskRow>().ToList();

    private void OpenSelected()
    {
        if (SelectedRows().FirstOrDefault() is { } row && row.Node.IsDirectory && !row.Node.IsSynthetic && row.Node.Children.Count > 0)
        {
            ShowFolder(row.Node);
        }
    }

    private void OnRowsSelectionChanged()
    {
        if (_syncingSelection)
        {
            return;
        }
        var selected = SelectedRows();
        OpenButton.IsEnabled = selected.Count == 1 && selected[0].Node.IsDirectory && !selected[0].Node.IsSynthetic && selected[0].Node.Children.Count > 0;
        CleanButton.IsEnabled = selected.Any(r => !r.Node.IsSynthetic);
        RenderMap();
    }

    private void RenderMap()
    {
        Map.Children.Clear();
        if (_current is null || Map.Bounds.Width <= 0 || Map.Bounds.Height <= 0)
        {
            return;
        }
        var shown = _rows.Take(120).ToList();
        var selected = new HashSet<DiskRow>(SelectedRows());
        var cells = TreemapLayout.Squarify(shown.Select(r => r.Node.SizeBytes).ToList(), 0, 0, Map.Bounds.Width, Map.Bounds.Height);
        foreach (var cell in cells)
        {
            var row = shown[cell.Index];
            var rated = row.Rating is not null;
            var isSel = selected.Contains(row);
            var block = new Border
            {
                Width = Math.Max(cell.Width - 3, 1),
                Height = Math.Max(cell.Height - 3, 1),
                Background = rated ? Ui.BandBrush(row.Rating!.Band.ToString()) : (row.Node.IsDirectory ? UnratedDir : UnratedFile),
                CornerRadius = new Avalonia.CornerRadius(8),
                BorderBrush = Ink,
                BorderThickness = new Avalonia.Thickness(isSel ? 3 : 0),
                Cursor = new Cursor(StandardCursorType.Hand),
                Tag = row,
            };
            if (cell.Width > 80 && cell.Height > 40)
            {
                var text = new StackPanel { Margin = new Avalonia.Thickness(8, 6), FlowDirection = Avalonia.Media.FlowDirection.LeftToRight };
                var fg = rated ? Brushes.White : Ink;
                text.Children.Add(new TextBlock { Text = row.Node.Name, Foreground = fg, FontSize = 12, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                text.Children.Add(new TextBlock { Text = ItemViewModel.FormatBytes(row.Node.SizeBytes), Foreground = fg, FontSize = 11, Opacity = 0.85 });
                block.Child = text;
            }
            ToolTip.SetTip(block, $"{row.Node.Name}\n{ItemViewModel.FormatBytes(row.Node.SizeBytes)}" + (rated ? $"\n{row.BandText}" : $"\n{Localizer.T("diskmap.unrated")}"));
            block.PointerPressed += (_, e) =>
            {
                if (e.GetCurrentPoint(block).Properties.IsLeftButtonPressed)
                {
                    Rows.SelectedItem = row;
                    Rows.ScrollIntoView(row, null);
                }
            };
            block.DoubleTapped += (_, _) =>
            {
                Rows.SelectedItem = row;
                OpenSelected();
            };
            Canvas.SetLeft(block, cell.X + 1);
            Canvas.SetTop(block, cell.Y + 1);
            Map.Children.Add(block);
        }
    }

    private async Task CleanSelectedAsync()
    {
        var rows = SelectedRows().Where(r => !r.Node.IsSynthetic).ToList();
        if (rows.Count == 0)
        {
            return;
        }
        var items = rows.Select(r => DiskMapSafety.ToCleanItem(r.Node, _byPath)).ToList();

        // Same popup as every other clean: every time, staging default, unrated picks flagged for a look.
        var confirm = new ConfirmWindow(ConfirmationSummaryBuilder.Build(items));
        if (await confirm.ShowDialog<bool>(this) != true)
        {
            return;
        }
        var request = new BatchRequest { Items = items, Mode = confirm.ChosenMode, StagingRoot = _stagingRoot };
        var progress = new ProgressWindow(request);
        await progress.ShowDialog(this);

        var done = new HashSet<string>(
            progress.Report?.Results.Where(r => r.Succeeded).Select(r => r.Item.Path) ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.Where(r => done.Contains(r.Node.Path)))
        {
            CleanedPaths.Add(row.Node.Path);
            row.Node.Detach();
        }
        if (_current is not null)
        {
            ShowFolder(_current);
        }
    }
}
