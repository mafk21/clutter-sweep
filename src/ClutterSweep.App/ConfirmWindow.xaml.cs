using ClutterSweep.Core.Batch;

namespace ClutterSweep.App;

/// <summary>The confirmation popup. Shown before every batch, no exceptions, no "don't ask again".</summary>
public partial class ConfirmWindow : System.Windows.Window
{
    public CleanMode ChosenMode { get; private set; } = CleanMode.Staging;

    public ConfirmWindow(ConfirmationSummaryBuilder.ConfirmationSummary summary)
    {
        InitializeComponent();
        SummaryText.Text = $"{summary.ItemCount} items selected, freeing {ItemViewModel.FormatBytes(summary.TotalBytes)}.";
        BandText.Text = string.Join("   ", summary.ByBand.OrderBy(p => p.Key).Select(p => $"{p.Key}: {p.Value}"));

        if (summary.ContainsCautionOrRisky)
        {
            CautionBox.Visibility = System.Windows.Visibility.Visible;
            CautionList.Text = string.Join(Environment.NewLine, summary.CautionOrRiskyPaths.Take(8))
                + (summary.CautionOrRiskyPaths.Count > 8 ? $"{Environment.NewLine}... and {summary.CautionOrRiskyPaths.Count - 8} more" : string.Empty);
        }
    }

    private void Confirm_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        ChosenMode = PermanentRadio.IsChecked == true ? CleanMode.Permanent : CleanMode.Staging;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
