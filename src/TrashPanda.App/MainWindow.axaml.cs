using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using TrashPanda.Core;
using TrashPanda.Core.Batch;
using TrashPanda.Core.Localization;

namespace TrashPanda.App;

public partial class MainWindow : Window
{
    private readonly List<ItemViewModel> _all = new();
    private readonly ObservableCollection<ItemViewModel> _shown = new();
    private readonly string _stagingRoot = StagingManager.DefaultRoot();
    private bool _scanned;
    private string _statusKey = "press.scan";
    private bool _loading;
    private string _statusKind = string.Empty;
    private object[] _statusArgs = Array.Empty<object>();

    public MainWindow()
    {
        InitializeComponent();
        Ui.Setup(this);
        Logo.Source = Ui.LoadLogo();
        MasterList.ItemsSource = _shown;
        ScanButton.Click += ScanButton_Click;
        CleanButton.Click += CleanButton_Click;
        SafeCleanButton.Click += SafeCleanButton_Click;
        StagingButton.Click += async (_, _) => await new StagingWindow(_stagingRoot).ShowDialog(this);
        TreemapButton.Click += async (_, _) => await new TreemapWindow(_all.Select(i => i.Item).ToList()).ShowDialog(this);
        DiskMapButton.Click += async (_, _) =>
        {
            var map = new DiskMapWindow(_all.Select(i => i.Item).ToList(), _stagingRoot, null);
            await map.ShowDialog(this);
            if (map.CleanedPaths.Count > 0)
            {
                _all.RemoveAll(v => map.CleanedPaths.Any(c =>
                    v.Path.Equals(c, StringComparison.OrdinalIgnoreCase)
                    || v.Path.StartsWith(c.TrimEnd(System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)));
                RefreshView();
                UpdateHero();
            }
        };
        SourceFilter.SelectionChanged += (_, _) => RefreshView();
        BandFilter.SelectionChanged += (_, _) => RefreshView();
        LanguagePicker.SelectionChanged += LanguageChanged;
        MasterList.SelectionChanged += (_, _) => ShowDetail();
        FillFilters(Array.Empty<string>());
        ApplyLanguage();
        UpdateHero();
    }

    private void FillFilters(IEnumerable<string> sources)
    {
        _loading = true;
        SourceFilter.Items.Clear();
        SourceFilter.Items.Add(new ComboBoxItem { Content = Localizer.T("all.sources") });
        foreach (var s in sources)
        {
            SourceFilter.Items.Add(new ComboBoxItem { Content = Localizer.Source(s), Tag = s });
        }
        SourceFilter.SelectedIndex = 0;
        BandFilter.Items.Clear();
        BandFilter.Items.Add(new ComboBoxItem { Content = Localizer.T("any.safety") });
        foreach (var band in Enum.GetNames<TrashPanda.Core.Models.SafetyBand>())
        {
            BandFilter.Items.Add(new ComboBoxItem { Content = Localizer.Band(band), Tag = band });
        }
        BandFilter.SelectedIndex = 0;
        _loading = false;
    }

    private async void ScanButton_Click(object? sender, RoutedEventArgs e)
    {
        ScanButton.IsEnabled = false;
        SetStatus("scanning");
        try
        {
            var items = await Task.Run(() => ClutterAggregator.WithDefaultFactories().ScanAsync());
            _all.Clear();
            foreach (var item in items)
            {
                // Only VerySafe/Safe rows start ticked. Caution and Risky are never pre-selected.
                var vm = new ItemViewModel { Item = item, IsSelected = item.RecommendedForSelection };
                vm.PropertyChanged += (_, a) =>
                {
                    if (a.PropertyName == nameof(ItemViewModel.IsSelected))
                    {
                        UpdateSelectionText();
                    }
                };
                _all.Add(vm);
            }
            FillFilters(items.Select(i => i.SourceId).Distinct().OrderBy(s => s));
            _scanned = true;
            _statusKind = "items";
            _statusArgs = new object[] { items.Count, ItemViewModel.FormatBytes(items.Sum(i => i.SizeBytes)) };
            ShowStatusFormatted();
            _statusKey = string.Empty;
            TreemapButton.IsEnabled = items.Count > 0;
            RefreshView();
            UpdateHero();
        }
        catch (Exception ex)
        {
            _statusKind = "scanfailed";
            _statusArgs = new object[] { ex.Message };
            ShowStatusFormatted();
            _statusKey = string.Empty;
        }
        finally
        {
            ScanButton.IsEnabled = true;
        }
    }

    private void RefreshView()
    {
        if (_loading)
        {
            return;
        }
        var source = SourceFilter.SelectedIndex > 0 ? (SourceFilter.SelectedItem as ComboBoxItem)?.Tag as string : null;
        var band = BandFilter.SelectedIndex > 0 ? (BandFilter.SelectedItem as ComboBoxItem)?.Tag as string : null;
        _shown.Clear();
        foreach (var vm in _all.Where(v => (source is null || v.Source == source) && (band is null || v.Band == band)))
        {
            _shown.Add(vm);
        }
        UpdateSelectionText();
    }

    private void UpdateHero()
    {
        if (!_scanned)
        {
            HeroNumber.Text = string.Empty;
            HeroLabel.Text = string.Empty;
            HeroSub.Text = Localizer.T("hero.empty");
            SafeCleanButton.IsEnabled = false;
            SafeCleanButton.Content = Localizer.T("hero.button");
            return;
        }
        var summary = ReclaimableSummary.Compute(_all.Select(i => i.Item));
        SafeCleanButton.Content = Localizer.T("hero.button");
        SafeCleanButton.IsEnabled = summary.SafeCount > 0;
        if (summary.SafeCount == 0)
        {
            HeroNumber.Text = string.Empty;
            HeroLabel.Text = string.Empty;
            HeroSub.Text = Localizer.T("hero.none");
            return;
        }
        HeroNumber.Text = ItemViewModel.FormatBytes(summary.SafeBytes);
        HeroLabel.Text = Localizer.T("hero.label");
        HeroSub.Text = Localizer.T("hero.sub").Replace("{0}", summary.SafeCount.ToString());
    }

    /// <summary>Ticks exactly the Very Safe and Safe rows, clears everything else, then runs the normal confirm flow.</summary>
    private async void SafeCleanButton_Click(object? sender, RoutedEventArgs e)
    {
        foreach (var vm in _all)
        {
            vm.IsSelected = vm.Item.Band is TrashPanda.Core.Models.SafetyBand.VerySafe or TrashPanda.Core.Models.SafetyBand.Safe;
        }
        UpdateSelectionText();
        CleanButton_Click(sender, e);
        await Task.CompletedTask;
    }

    private void UpdateSelectionText()
    {
        var selected = _all.Where(i => i.IsSelected).ToList();
        SelectionText.Text = ItemViewModel.Ltr($"{selected.Count} / {_all.Count}   {ItemViewModel.FormatBytes(selected.Sum(i => i.SizeBytes))}");
        CleanButton.IsEnabled = selected.Count > 0;
    }

    private async void CleanButton_Click(object? sender, RoutedEventArgs e)
    {
        var selected = _all.Where(i => i.IsSelected).Select(i => i.Item).ToList();
        if (selected.Count == 0)
        {
            return;
        }

        // The popup appears before EVERY batch. There is deliberately no "don't ask again".
        var confirm = new ConfirmWindow(ConfirmationSummaryBuilder.Build(selected));
        if (await confirm.ShowDialog<bool>(this) != true)
        {
            return;
        }

        var request = new BatchRequest { Items = selected, Mode = confirm.ChosenMode, StagingRoot = _stagingRoot };
        var progress = new ProgressWindow(request);
        await progress.ShowDialog(this);

        var done = new HashSet<string>(
            progress.Report?.Results.Where(r => r.Succeeded).Select(r => r.Item.Path) ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        _all.RemoveAll(v => done.Contains(v.Path));
        RefreshView();
        UpdateHero();
        if (progress.Report is { } report)
        {
            _statusKind = report.Mode == CleanMode.Staging ? "result+undo" : "result";
            _statusArgs = new object[] { report.SucceededCount, report.FailedCount, ItemViewModel.FormatBytes(report.FreedBytes) };
        }
        else
        {
            _statusKind = "cancelled";
            _statusArgs = Array.Empty<object>();
        }
        ShowStatusFormatted();
        _statusKey = string.Empty;
    }

    private void ShowDetail()
    {
        if (MasterList.SelectedItem is not ItemViewModel vm)
        {
            DetailTitle.Text = string.Empty;
            DetailWhat.Text = Localizer.T("detail.pick");
            DetailIf.Text = string.Empty;
            return;
        }
        var e = vm.Explain(Localizer.CurrentLanguage);
        DetailTitle.Text = e.Title;
        DetailWhat.Text = Localizer.T("detail.what") + ": " + e.What;
        DetailIf.Text = Localizer.T("detail.if") + ": " + e.IfDeleted;
    }

    private void ShowStatusFormatted()
    {
        StatusText.Text = _statusKind switch
        {
            "items" => Localizer.F("status.items", _statusArgs),
            "scanfailed" => Localizer.F("status.scanfailed", _statusArgs),
            "result" => Localizer.F("status.result", _statusArgs),
            "result+undo" => Localizer.F("status.result", _statusArgs) + Localizer.T("status.undo"),
            "cancelled" => Localizer.T("status.cancelled"),
            _ => StatusText.Text,
        };
    }

    private void SetStatus(string key)
    {
        _statusKind = string.Empty;
        _statusKey = key;
        StatusText.Text = Localizer.T(key);
    }

    private void LanguageChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (LanguagePicker.SelectedItem is ComboBoxItem { Tag: string language })
        {
            Localizer.SetLanguage(language);
            ApplyLanguage();
        }
    }

    private void ApplyLanguage()
    {
        FlowDirection = Localizer.IsRtl ? Avalonia.Media.FlowDirection.RightToLeft : Avalonia.Media.FlowDirection.LeftToRight;
        Title = Localizer.T("app.title");
        TaglineText.Text = Localizer.T("tagline");
        LanguageLabel.Text = Localizer.T("language");
        ScanButton.Content = Localizer.T("scan");
        CleanButton.Content = Localizer.T("clean");
        StagingButton.Content = Localizer.T("staging");
        TreemapButton.Content = Localizer.T("treemap");
        DiskMapButton.Content = Localizer.T("diskmap");
        SourceLabel.Text = Localizer.T("source");
        SafetyLabel.Text = Localizer.T("safety");
        UpdateHero();
        MasterList.Columns[1].Header = Localizer.T("col.score");
        MasterList.Columns[2].Header = Localizer.T("col.safety");
        MasterList.Columns[3].Header = Localizer.T("col.size");
        MasterList.Columns[4].Header = Localizer.T("col.source");
        MasterList.Columns[5].Header = Localizer.T("col.path");
        MasterList.Columns[6].Header = Localizer.T("col.why");
        if (_statusKey.Length > 0)
        {
            StatusText.Text = Localizer.T(_statusKey);
        }
        else
        {
            ShowStatusFormatted();
        }
        RefreshView();
        ShowDetail();
        var src = SourceFilter.SelectedIndex;
        var band = BandFilter.SelectedIndex;
        FillFilters(_all.Select(i => i.Source).Distinct().OrderBy(s => s));
        SourceFilter.SelectedIndex = Math.Min(src, SourceFilter.Items.Count - 1);
        BandFilter.SelectedIndex = Math.Min(band, BandFilter.Items.Count - 1);
        _ = _scanned;
    }
}
