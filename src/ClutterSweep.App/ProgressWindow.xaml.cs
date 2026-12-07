using ClutterSweep.Core.Batch;

namespace ClutterSweep.App;

public partial class ProgressWindow : System.Windows.Window
{
    private readonly BatchRequest _request;
    private readonly CancellationTokenSource _cts = new();

    public BatchReport? Report { get; private set; }

    public ProgressWindow(BatchRequest request)
    {
        InitializeComponent();
        _request = request;
        Bar.Maximum = request.Items.Count;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        var progress = new Progress<BatchProgress>(p =>
        {
            Bar.Value = p.Completed;
            CurrentText.Text = string.IsNullOrEmpty(p.CurrentPath) ? string.Empty : $"{p.Completed + 1} of {p.Total}: {p.CurrentPath}";
        });

        Report = await new BatchExecutor().ExecuteAsync(_request, progress, _cts.Token);

        HeadingText.Text = Report.Cancelled ? "Cancelled" : "Done";
        CurrentText.Text = string.Empty;
        CancelButton.Visibility = System.Windows.Visibility.Collapsed;
        CloseButton.Visibility = System.Windows.Visibility.Visible;
        ResultsText.Visibility = System.Windows.Visibility.Visible;

        var lines = new List<string>
        {
            $"{Report.SucceededCount} cleaned, {Report.FailedCount} failed, {ItemViewModel.FormatBytes(Report.FreedBytes)} freed.",
        };
        lines.Add(Report.Mode == CleanMode.Staging
            ? "Everything sits in the Staging folder; undo any item from there."
            : "Deleted permanently.");
        foreach (var failure in Report.Results.Where(r => !r.Succeeded).Take(6))
        {
            lines.Add($"Failed: {failure.Item.Path} ({failure.Error})");
        }
        ResultsText.Text = string.Join(Environment.NewLine, lines);
    }

    private void Cancel_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        _cts.Cancel();
        CancelButton.IsEnabled = false;
        CurrentText.Text = "Cancelling after the current item...";
    }

    private void Close_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        Close();
    }
}
