using Avalonia.Controls;
using TrashPanda.Core.Batch;
using TrashPanda.Core.Localization;

namespace TrashPanda.App;

/// <summary>The confirmation popup. Shown before every batch, no exceptions, no "don't ask again".</summary>
public partial class ConfirmWindow : Window
{
    public CleanMode ChosenMode { get; private set; } = CleanMode.Staging;

    public ConfirmWindow() : this(ConfirmationSummaryBuilder.Build(Array.Empty<TrashPanda.Core.Models.ClutterItem>()))
    {
    }

    public ConfirmWindow(ConfirmationSummaryBuilder.ConfirmationSummary summary)
    {
        InitializeComponent();
        Ui.Setup(this);
        Title = Localizer.T("confirm.title");
        Heading.Text = Localizer.T("confirm.heading");
        CautionHeading.Text = Localizer.T("confirm.caution");
        WhatText.Text = Localizer.T("confirm.what");
        StagingTitle.Text = Localizer.T("staging.option");
        StagingDesc.Text = Localizer.T("staging.desc");
        PermanentTitle.Text = Localizer.T("permanent.option");
        PermanentDesc.Text = Localizer.T("permanent.desc");
        ConfirmButton.Content = Localizer.T("confirm.button");
        CancelButton.Content = Localizer.T("cancel");

        SummaryText.Text = Localizer.F("confirm.summary", summary.ItemCount, ItemViewModel.FormatBytes(summary.TotalBytes));
        BandText.Text = string.Join("   ", summary.ByBand.OrderBy(p => p.Key).Select(p => $"{Localizer.Band(p.Key.ToString())}: {p.Value}"));

        if (summary.CloudItemCount > 0)
        {
            CloudText.Text = Localizer.F("confirm.cloud", summary.CloudItemCount);
            CloudText.IsVisible = true;
        }

        if (summary.ContainsCautionOrRisky)
        {
            CautionBox.IsVisible = true;
            CautionList.Text = string.Join(Environment.NewLine, summary.CautionOrRiskyPaths.Take(8))
                + (summary.CautionOrRiskyPaths.Count > 8 ? $"{Environment.NewLine}... +{summary.CautionOrRiskyPaths.Count - 8}" : string.Empty);
        }

        ConfirmButton.Click += (_, _) =>
        {
            ChosenMode = PermanentRadio.IsChecked == true ? CleanMode.Permanent : CleanMode.Staging;
            Close(true);
        };
        CancelButton.Click += (_, _) => Close(false);
    }
}
