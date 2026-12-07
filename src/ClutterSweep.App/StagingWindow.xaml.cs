using ClutterSweep.Core.Batch;

namespace ClutterSweep.App;

public partial class StagingWindow : System.Windows.Window
{
    private readonly StagingManager _staging;

    public StagingWindow(string stagingRoot)
    {
        InitializeComponent();
        _staging = new StagingManager(stagingRoot);
        Loaded += (_, _) => Reload();
    }

    private void Reload()
    {
        Grid.ItemsSource = _staging.ListStaged().OrderByDescending(e => e.Timestamp).ToList();
    }

    private void Restore_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        foreach (var entry in Grid.SelectedItems.Cast<StagingManager.ManifestEntry>().ToList())
        {
            _staging.Restore(entry.StagedPath, entry.OriginalPath, out _);
        }
        Reload();
    }

    private void Discard_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var selected = Grid.SelectedItems.Cast<StagingManager.ManifestEntry>().ToList();
        if (selected.Count == 0)
        {
            return;
        }
        var answer = System.Windows.MessageBox.Show(
            this,
            $"Discard {selected.Count} staged item(s) permanently? This cannot be undone.",
            "Discard permanently",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);
        if (answer != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }
        foreach (var entry in selected)
        {
            _staging.Discard(entry.StagedPath, out _);
        }
        Reload();
    }

    private void Refresh_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        Reload();
    }
}
