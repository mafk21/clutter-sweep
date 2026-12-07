using TrashPanda.Core.KnownJunk;
using TrashPanda.Core.Models;

namespace TrashPanda.Core.Localization;

/// <summary>
/// Reasons are produced in English by the engine (the CLI and tests rely on that). The UI passes them
/// through here to show the current language. Unknown strings fall back to English, never to a blank.
/// </summary>
public static class ReasonLocalizer
{
    private static readonly Dictionary<string, string> Ar = new(StringComparer.Ordinal)
    {
        ["Empty folder, holds no files"] = "مجلد فارغ لا يحتوي على ملفات",
        ["Sits in the Downloads folder"] = "موجود في مجلد التنزيلات",
        ["Has not been modified in a long time"] = "لم يتم تعديله منذ وقت طويل",
        ["Sits on the Desktop"] = "موجود على سطح المكتب",
        ["Only large, size alone is not junk"] = "كبير فقط، والحجم وحده لا يعني أنه غير مهم",
        ["Another exact copy of this file exists"] = "توجد نسخة أخرى مطابقة لهذا الملف",
        ["A near-identical picture exists"] = "توجد صورة شبه مطابقة",
        ["Screenshot or screen recording"] = "لقطة أو تسجيل للشاشة",
        ["App cache, log or system thumbnail file, apps rebuild it on their own"] = "ذاكرة مؤقتة أو سجل أو مصغّرات نظام، تعيد التطبيقات بناءها بنفسها",
        ["Already in the Trash, you deleted it once"] = "موجود أصلاً في سلة المحذوفات، حذفته من قبل",
        ["Rebuildable project folder"] = "مجلد مشروع يمكن إعادة بنائه",
        ["Folder left behind by an uninstalled app"] = "مجلد بقي بعد حذف تطبيق",
        ["Temporary or partial-download file type"] = "نوع ملف مؤقت أو تنزيل غير مكتمل",
        ["Installer in Downloads, can be re-downloaded if ever needed"] = "مثبّت في التنزيلات، يمكن تنزيله من جديد عند الحاجة",
        ["Personal content type, review before deleting"] = "نوع محتوى شخصي، راجعه قبل الحذف",
        ["Used in the last 30 days"] = "استُخدم خلال آخر 30 يوماً",
        ["Untouched for a very long time"] = "لم يُمسّ منذ وقت طويل جداً",
        ["Project changed in the last 14 days, close it out first"] = "تغيّر المشروع خلال آخر 14 يوماً، أنهِ العمل عليه أولاً",
        ["Picked by you from the disk map, not rated by the scan"] = "اخترته أنت من خريطة القرص ولم يقيّمه الفحص",
        ["No installed app matches this folder; likely left behind by an uninstall"] = "لا يوجد تطبيق مثبّت يطابق هذا المجلد، غالباً بقي بعد حذف تطبيق",
    };

    private static readonly Dictionary<string, string> CategoryAr = new(StringComparer.Ordinal)
    {
        [nameof(ClutterCategory.DownloadBuildup)] = "تراكم التنزيلات",
        [nameof(ClutterCategory.DesktopClutter)] = "فوضى سطح المكتب",
        [nameof(ClutterCategory.BigFile)] = "ملف كبير",
        [nameof(ClutterCategory.OldFile)] = "ملف قديم",
        [nameof(ClutterCategory.EmptyFolder)] = "مجلد فارغ",
        [nameof(ClutterCategory.DuplicateFile)] = "نسخة مطابقة",
        [nameof(ClutterCategory.SimilarPic)] = "صورة مشابهة",
        [nameof(ClutterCategory.ScreenshotPile)] = "لقطات شاشة",
        [nameof(ClutterCategory.UninstallLeftover)] = "بقايا تطبيق",
        [nameof(ClutterCategory.CacheOrLog)] = "ذاكرة مؤقتة أو سجل",
        [nameof(ClutterCategory.TrashContents)] = "محتوى سلة المحذوفات",
        [nameof(ClutterCategory.DevArtifact)] = "مجلد مشروع",
    };

    private const string RecognisedPrefix = "Recognised: ";
    private const string RecognisedSuffix = ", rebuilt or re-downloaded by the tool itself";
    private const string AlsoPrefix = "Also flagged as: ";
    private const string NearPrefix = "Looks nearly identical to ";
    private const string CloudPrefix = "Synced cloud folder (";
    private const string CloudSuffix = "): deleting here may remove it from your other devices too";
    private const string DupPrefix = "Exact duplicate of ";

    public static string Translate(string reason, string lang)
    {
        if (lang != "ar")
        {
            return reason;
        }
        if (Ar.TryGetValue(reason, out var exact))
        {
            return exact;
        }
        if (reason.StartsWith(RecognisedPrefix, StringComparison.Ordinal) && reason.EndsWith(RecognisedSuffix, StringComparison.Ordinal))
        {
            var title = reason[RecognisedPrefix.Length..^RecognisedSuffix.Length];
            var entry = KnownJunkCatalog.All.FirstOrDefault(e => e.TitleEn == title);
            return "معروف: " + (entry?.TitleAr ?? title) + "، تعيد الأداة بناءه أو تنزيله بنفسها";
        }
        if (reason.StartsWith(CloudPrefix, StringComparison.Ordinal) && reason.EndsWith(CloudSuffix, StringComparison.Ordinal))
        {
            var provider = reason[CloudPrefix.Length..^CloudSuffix.Length];
            return $"مجلد مزامنة سحابية ({provider}): الحذف هنا قد يحذفه من أجهزتك الأخرى أيضاً";
        }
        if (reason.StartsWith(AlsoPrefix, StringComparison.Ordinal))
        {
            var name = reason[AlsoPrefix.Length..];
            return "مصنف أيضاً: " + (CategoryAr.TryGetValue(name, out var c) ? c : name);
        }
        if (reason.StartsWith(NearPrefix, StringComparison.Ordinal))
        {
            return "يبدو مطابقاً تقريباً لـ " + reason[NearPrefix.Length..];
        }
        if (reason.StartsWith(DupPrefix, StringComparison.Ordinal))
        {
            return "نسخة مطابقة تماماً لـ " + reason[DupPrefix.Length..];
        }
        return reason;
    }

    public static string Join(IEnumerable<string> reasons, string lang) =>
        string.Join(lang == "ar" ? "؛ " : "; ", reasons.Select(r => Translate(r, lang)));
}
