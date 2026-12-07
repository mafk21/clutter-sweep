using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using TrashPanda.Core.Localization;

namespace TrashPanda.App;

internal static class Ui
{
    public static WindowIcon LoadIcon()
    {
        using var stream = AssetLoader.Open(new Uri("avares://TrashPanda/Assets/trashpanda.png"));
        return new WindowIcon(new Bitmap(stream));
    }

    public static Bitmap LoadLogo()
    {
        using var stream = AssetLoader.Open(new Uri("avares://TrashPanda/Assets/trashpanda.png"));
        return new Bitmap(stream);
    }

    public static void Setup(Window window)
    {
        window.Icon = LoadIcon();
        window.FlowDirection = Localizer.IsRtl ? Avalonia.Media.FlowDirection.RightToLeft : Avalonia.Media.FlowDirection.LeftToRight;
    }

    public static IBrush BandBrush(string band) => band switch
    {
        "VerySafe" => new SolidColorBrush(Color.Parse("#0F6B6B")),
        "Safe" => new SolidColorBrush(Color.Parse("#3B6EA5")),
        "Caution" => new SolidColorBrush(Color.Parse("#D97B29")),
        _ => new SolidColorBrush(Color.Parse("#B5452A")),
    };
}
