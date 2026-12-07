using Avalonia.Controls;
using TrashPanda.Core.Batch;
using TrashPanda.Core.Localization;

namespace TrashPanda.App;

public partial class StagingWindow : Window
{
    private readonly StagingManager _staging;

    public sealed record Row(StagingManager.ManifestEntry Entry)
    {
        public string When => ItemViewModel.Ltr(Entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
        public string OriginalPath => Entry.OriginalPath;
        public string StagedPath => Entry.StagedPath;
    }

    public StagingWindow() : this(StagingManager.DefaultRoot())
    {
    }

    public StagingWindow(string stagingRoot)
    {
        InitializeComponent();
        Ui.Setup(this);
        _staging = new StagingManager(stagingRoot);
        Title = Localizer.T("staging.title");
        HelpText.Text = Localizer.T("staging.help");
        RestoreButton.Content = Localizer.T("restore");
        DiscardButton.Content = Localizer.T("discard");
        RefreshButton.Content = Localizer.T("refresh");
        Grid.Columns[0].Header = Localizer.T("col.staged");
        Grid.Columns[1].Header = Localizer.T("col.original");
        Grid.Columns[2].Header = Localizer.T("col.copy");
        RestoreButton.Click += (_, _) =>
        {
            foreach (var row in Selected())
            {
                _staging.Restore(row.Entry.StagedPath, row.Entry.OriginalPath, out _);
            }
            Reload();
        };
        DiscardButton.Click += async (_, _) =>
        {
            var selected = Selected();
            if (selected.Count == 0 || !await AskAsync($"{selected.Count}: {Localizer.T("discard.confirm")}"))
            {
                return;
            }
            foreach (var row in selected)
            {
                _staging.Discard(row.Entry.StagedPath, out _);
            }
            Reload();
        };
        RefreshButton.Click += (_, _) => Reload();
        Reload();
    }

    private List<Row> Selected() => Grid.SelectedItems.Cast<Row>().ToList();

    private void Reload() =>
        Grid.ItemsSource = _staging.ListStaged().OrderByDescending(e => e.Timestamp).Select(e => new Row(e)).ToList();

    private async Task<bool> AskAsync(string text)
    {
        var dialog = new Window
        {
            Title = Localizer.T("discard"), Width = 440, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, FlowDirection = FlowDirection,
        };
        var yes = new Button { Content = Localizer.T("yes.discard"), Classes = { "danger" } };
        var no = new Button { Content = Localizer.T("cancel"), Margin = new Avalonia.Thickness(0) };
        yes.Click += (_, _) => dialog.Close(true);
        no.Click += (_, _) => dialog.Close(false);
        dialog.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(24), Spacing = 16,
            Children =
            {
                new TextBlock { Text = text, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { yes, no } },
            },
        };
        return await dialog.ShowDialog<bool>(this);
    }
}
