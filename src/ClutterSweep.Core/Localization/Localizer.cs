namespace ClutterSweep.Core.Localization;

/// <summary>
/// Tiny two-language string table (English + Arabic). Open-source friendly: adding a
/// language is adding one dictionary. English is the fallback for any missing key.
/// </summary>
public static class Localizer
{
    public static string CurrentLanguage { get; private set; } = "en";

    public static event Action? LanguageChanged;

    public static void SetLanguage(string language)
    {
        if (CurrentLanguage != language)
        {
            CurrentLanguage = language;
            LanguageChanged?.Invoke();
        }
    }

    private static readonly Dictionary<string, string> En = new()
    {
        ["app.title"] = "ClutterSweep",
        ["scan"] = "Scan",
        ["clean"] = "Clean selected",
        ["staging"] = "Staging folder",
        ["treemap"] = "Treemap",
        ["source"] = "Source:",
        ["safety"] = "Safety:",
        ["language"] = "Language:",
        ["press.scan"] = "Press Scan to build the master list.",
        ["confirm.title"] = "Confirm clean",
        ["confirm.question"] = "Clean these items?",
        ["staging.option"] = "Move to staging folder (default)",
        ["permanent.option"] = "Delete permanently",
    };

    private static readonly Dictionary<string, string> Ar = new()
    {
        ["app.title"] = "ClutterSweep",
        ["scan"] = "فحص",
        ["clean"] = "تنظيف المحدد",
        ["staging"] = "مجلد التجهيز",
        ["treemap"] = "خريطة المساحة",
        ["source"] = "المصدر:",
        ["safety"] = "الأمان:",
        ["language"] = "اللغة:",
        ["press.scan"] = "اضغط فحص لبناء القائمة.",
        ["confirm.title"] = "تأكيد التنظيف",
        ["confirm.question"] = "تنظيف هذه العناصر؟",
        ["staging.option"] = "نقل إلى مجلد التجهيز (الافتراضي)",
        ["permanent.option"] = "حذف نهائي",
    };

    public static string T(string key)
    {
        var table = CurrentLanguage == "ar" ? Ar : En;
        return table.TryGetValue(key, out var value) ? value : En.TryGetValue(key, out var fallback) ? fallback : key;
    }
}
