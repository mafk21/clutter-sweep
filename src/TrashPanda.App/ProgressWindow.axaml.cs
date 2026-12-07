using Avalonia.Controls;
using TrashPanda.Core.Batch;
using TrashPanda.Core.Localization;

namespace TrashPanda.App;

public partial class ProgressWindow : Window
{
    private readonly BatchRequest? _request;
    private readonly CancellationTokenSource _cts = new();

    public BatchReport? Report { get; private set; }

    public ProgressWindow()
    {
        InitializeComponent();
    }

    public ProgressWindow(BatchRequest request) : this()
    {
        Ui.Setup(this);
        _request = request;
        Title = Localizer.T("cleaning");
        HeadingText.Text = Localizer.T("cleaning");
        CancelButton.Content = Localizer.T("cancel");
        CloseButton.Content = Localizer.T("close");
        Bar.Maximum = request.Items.Count;
        Opened += async (_, _) => await RunAsync();
        CancelButton.Click += (_, _) =>
        {
            _cts.Cancel();
            CancelButton.IsEnabled = false;
        };
        CloseButton.Click += (_, _) => Close();
    }

    private async Task RunAsync()
    {
        var progress = new Progress<BatchProgress>(p =>
        {
            Bar.Value = p.Completed;
            CurrentText.Text = string.IsNullOrEmpty(p.CurrentPath) ? string.Empty : $"{p.Completed + 1} / {p.Total}: {p.CurrentPath}";
        });

        Report = await Task.Run(() => new BatchExecutor().ExecuteAsync(_request!, progress, _cts.Token));

        HeadingText.Text = Report.Cancelled ? Localizer.T("status.cancelled") : Localizer.T("progress.done");
        CurrentText.Text = string.Empty;
        CancelButton.IsVisible = false;
        CloseButton.IsVisible = true;
        ResultsText.IsVisible = true;

        var lines = new List<string>
        {
            Localizer.F("status.result", Report.SucceededCount, Report.FailedCount, ItemViewModel.FormatBytes(Report.FreedBytes)),
            Report.Mode == CleanMode.Staging ? Localizer.T("staging.desc") : Localizer.T("permanent.desc"),
        };
        foreach (var failure in Report.Results.Where(r => !r.Succeeded).Take(6))
        {
            lines.Add($"{Localizer.T("progress.failed")}: {failure.Item.Path} ({failure.Error})");
        }
        ResultsText.Text = string.Join(Environment.NewLine, lines);
    }
}
