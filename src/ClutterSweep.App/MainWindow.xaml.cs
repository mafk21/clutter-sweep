using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using ClutterSweep.Core;
using ClutterSweep.Core.Batch;
using ClutterSweep.Core.Localization;

namespace ClutterSweep.App;

public partial class MainWindow : System.Windows.Window
{
    private readonly ObservableCollection<ItemViewModel> _items = new();
    private readonly ICollectionView _view;
    private readonly string _stagingRoot = StagingManager.DefaultRoot();

    public MainWindow()
    {
        InitializeComponent();
        MasterList.ItemsSource = _items;
        _view = CollectionViewSource.GetDefaultView(_items);
        _view.Filter = FilterPredicate;

        SourceFilter.Items.Add("(all sources)");
        BandFilter.Items.Add("(any safety)");
        foreach (var band in Enum.GetNames<ClutterSweep.Core.Models.SafetyBand>())
        {
            BandFilter.Items.Add(band);
        }
        SourceFilter.SelectedIndex = 0;
        BandFilter.SelectedIndex = 0;
    }

    private async void ScanButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        ScanButton.IsEnabled = false;
        StatusText.Text = "Scanning...";
        try
        {
            var items = await ClutterAggregator.WithDefaultFactories().ScanAsync();
            _items.Clear();
            foreach (var item in items)
            {
                // Only VerySafe/Safe rows start ticked. Caution and Risky are never pre-selected.
                var vm = new ItemViewModel { Item = item, IsSelected = item.RecommendedForSelection };
                vm.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(ItemViewModel.IsSelected))
                    {
                        UpdateSelectionText();
                    }
                };
                _items.Add(vm);
            }

            var sources = items.Select(i => i.SourceId).Distinct().OrderBy(s => s).ToList();
            var current = SourceFilter.SelectedItem as string ?? "(all sources)";
            SourceFilter.Items.Clear();
            SourceFilter.Items.Add("(all sources)");
            foreach (var source in sources)
            {
                SourceFilter.Items.Add(source);
            }
            SourceFilter.SelectedIndex = 0;

            StatusText.Text = $"{items.Count} items, {ItemViewModel.FormatBytes(items.Sum(i => i.SizeBytes))} potentially reclaimable.";
            TreemapButton.IsEnabled = items.Count > 0;
            UpdateSelectionText();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Scan failed: " + ex.Message;
        }
        finally
        {
            ScanButton.IsEnabled = true;
        }
    }

    private bool FilterPredicate(object obj)
    {
        if (obj is not ItemViewModel vm)
        {
            return false;
        }
        if (SourceFilter.SelectedItem is string source && source != "(all sources)" && vm.Source != source)
        {
            return false;
        }
        if (BandFilter.SelectedItem is string band && band != "(any safety)" && vm.Band != band)
        {
            return false;
        }
        return true;
    }

    private void FilterChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _view?.Refresh();
    }

    private void UpdateSelectionText()
    {
        var selected = _items.Where(i => i.IsSelected).ToList();
        SelectionText.Text = $"{selected.Count} selected, {ItemViewModel.FormatBytes(selected.Sum(i => i.SizeBytes))}";
        CleanButton.IsEnabled = selected.Count > 0;
    }

    private void CleanButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        UpdateSelectionText();
        var selected = _items.Where(i => i.IsSelected).Select(i => i.Item).ToList();
        if (selected.Count == 0)
        {
            return;
        }

        // The popup appears before EVERY batch. There is deliberately no "don't ask again".
        var confirm = new ConfirmWindow(ConfirmationSummaryBuilder.Build(selected)) { Owner = this };
        if (confirm.ShowDialog() != true)
        {
            return;
        }

        var request = new BatchRequest
        {
            Items = selected,
            Mode = confirm.ChosenMode,
            StagingRoot = _stagingRoot,
        };

        var progress = new ProgressWindow(request) { Owner = this };
        progress.ShowDialog();

        var done = new HashSet<string>(
            progress.Report?.Results.Where(r => r.Succeeded).Select(r => r.Item.Path) ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        for (var i = _items.Count - 1; i >= 0; i--)
        {
            if (done.Contains(_items[i].Path))
            {
                _items.RemoveAt(i);
            }
        }
        UpdateSelectionText();
        StatusText.Text = progress.Report is { } report
            ? $"Batch done: {report.SucceededCount} cleaned, {report.FailedCount} failed, {ItemViewModel.FormatBytes(report.FreedBytes)} freed{(report.Mode == CleanMode.Staging ? " (undo available in Staging)" : string.Empty)}."
            : "Batch cancelled.";
    }

    private void StagingButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        new StagingWindow(_stagingRoot) { Owner = this }.ShowDialog();
    }

    private void TreemapButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        new TreemapWindow(_items.Select(i => i.Item).ToList()) { Owner = this }.ShowDialog();
    }

    private void LanguageChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (LanguagePicker.SelectedItem is System.Windows.Controls.ComboBoxItem { Tag: string language })
        {
            Localizer.SetLanguage(language);
            ApplyLanguage();
        }
    }

    private void ApplyLanguage()
    {
        Title = Localizer.T("app.title");
        ScanButton.Content = Localizer.T("scan");
        CleanButton.Content = Localizer.T("clean");
        StagingButton.Content = Localizer.T("staging");
        TreemapButton.Content = Localizer.T("treemap");
        if (StatusText.Text.StartsWith("Press Scan") || StatusText.Text.StartsWith("اضغط"))
        {
            StatusText.Text = Localizer.T("press.scan");
        }
    }
}
