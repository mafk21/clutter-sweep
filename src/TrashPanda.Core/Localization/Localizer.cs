namespace TrashPanda.Core.Localization;

/// <summary>
/// Tiny two-language string table (English + Arabic). Open-source friendly: adding a
/// language is adding one dictionary. English is the fallback for any missing key.
/// </summary>
public static class Localizer
{
    public static bool IsRtl => CurrentLanguage == "ar";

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
        ["app.title"] = "TrashPanda",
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
        ["tagline"] = "Clean up files, safely.",
        ["all.sources"] = "(all sources)",
        ["any.safety"] = "(any safety)",
        ["scanning"] = "Scanning...",
        ["col.score"] = "Score",
        ["col.safety"] = "Safety",
        ["col.size"] = "Size",
        ["col.source"] = "Source",
        ["col.path"] = "Path",
        ["col.why"] = "Why this score",
        ["confirm.heading"] = "Clean these items?",
        ["confirm.caution"] = "Some items are marked Caution or Risky. Look at them before confirming:",
        ["confirm.what"] = "What should happen to them?",
        ["staging.desc"] = "Nothing is truly gone. You can undo any item from the Staging folder until you empty it.",
        ["permanent.desc"] = "Cannot be undone.",
        ["confirm.button"] = "Confirm clean",
        ["cancel"] = "Cancel",
        ["close"] = "Close",
        ["cleaning"] = "Cleaning...",
        ["staging.title"] = "Staging folder",
        ["staging.help"] = "Everything you cleaned with 'Move to staging' sits here. Restore puts an item back exactly where it came from. Discard deletes it for good.",
        ["restore"] = "Restore selected",
        ["discard"] = "Discard selected permanently",
        ["refresh"] = "Refresh",
        ["discard.confirm"] = "This cannot be undone. Discard permanently?",
        ["yes.discard"] = "Discard",
        ["col.staged"] = "Staged",
        ["col.original"] = "Original location",
        ["col.copy"] = "Staged copy",
        ["hero.label"] = "you can safely get back",
        ["hero.sub"] = "{0} items rated Very Safe or Safe. They move to the staging folder first, so you can undo.",
        ["hero.empty"] = "Scan to see how much space you can safely reclaim.",
        ["hero.none"] = "Nothing rated Safe was found. Your disk is in decent shape.",
        ["hero.button"] = "Clean Safe items",
        ["band.VerySafe"] = "Very Safe",
        ["band.Safe"] = "Safe",
        ["band.Caution"] = "Caution",
        ["band.Risky"] = "Risky",
        ["src.downloads"] = "downloads",
        ["src.desktop"] = "desktop",
        ["src.big-files"] = "big files",
        ["src.old-files"] = "old files",
        ["src.empty-folders"] = "empty folders",
        ["src.duplicates"] = "duplicates",
        ["src.similar-pics"] = "similar pics",
        ["src.screenshots"] = "screenshots",
        ["src.leftovers"] = "leftovers",
        ["src.system-junk"] = "caches and logs",
        ["src.known-junk"] = "known junk",
        ["src.disk-map"] = "disk map",
        ["status.items"] = "{0} items, {1}",
        ["status.result"] = "{0} cleaned, {1} failed, {2} freed",
        ["status.undo"] = " (undo in Staging)",
        ["status.cancelled"] = "Cancelled",
        ["status.scanfailed"] = "Scan failed: {0}",
        ["progress.done"] = "Done",
        ["progress.failed"] = "Failed",
        ["confirm.summary"] = "{0} items, {1}",
        ["diskmap"] = "Disk map",
        ["diskmap.title"] = "Disk map",
        ["diskmap.folder"] = "Folder:",
        ["diskmap.scan"] = "Scan folder",
        ["diskmap.up"] = "Up",
        ["diskmap.open"] = "Open folder",
        ["diskmap.stage"] = "Clean selected...",
        ["diskmap.scanning"] = "Scanning... {0} files so far",
        ["diskmap.done"] = "{0} in {1} files. Double-click a block to open it.",
        ["diskmap.help"] = "Bigger block, more space. Teal, blue, amber and red blocks were rated by the scan. Grey blocks are not rated: you decide, and they always show a warning before cleaning.",
        ["diskmap.empty"] = "Nothing here.",
        ["col.name"] = "Name",
        ["col.share"] = "Share",
        ["diskmap.unrated"] = "not rated",
        ["confirm.cloud"] = "{0} items are in synced cloud folders. Deleting them can remove them from your other devices and online too.",
        ["detail.pick"] = "Click a row to see what it is and what happens if you delete it.",
        ["detail.what"] = "What it is",
        ["detail.if"] = "If you delete it",
        ["treemap.help"] = "Where the reclaimable space sits. Bigger block, bigger item. Color is the safety score: teal Very Safe, blue Safe, amber Caution, red Risky.",
    };

    private static readonly Dictionary<string, string> Ar = new()
    {
        ["app.title"] = "TrashPanda",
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
        ["tagline"] = "نظّف ملفاتك بأمان.",
        ["all.sources"] = "(كل المصادر)",
        ["any.safety"] = "(أي مستوى أمان)",
        ["scanning"] = "جارٍ الفحص...",
        ["col.score"] = "الدرجة",
        ["col.safety"] = "الأمان",
        ["col.size"] = "الحجم",
        ["col.source"] = "المصدر",
        ["col.path"] = "المسار",
        ["col.why"] = "سبب الدرجة",
        ["confirm.heading"] = "تنظيف هذه العناصر؟",
        ["confirm.caution"] = "بعض العناصر مصنفة حذر أو خطر. راجعها قبل التأكيد:",
        ["confirm.what"] = "ماذا يحدث لها؟",
        ["staging.desc"] = "لا شيء يضيع فعلاً. يمكنك التراجع عن أي عنصر من مجلد التجهيز حتى تفرّغه.",
        ["permanent.desc"] = "لا يمكن التراجع.",
        ["confirm.button"] = "تأكيد التنظيف",
        ["cancel"] = "إلغاء",
        ["close"] = "إغلاق",
        ["cleaning"] = "جارٍ التنظيف...",
        ["staging.title"] = "مجلد التجهيز",
        ["staging.help"] = "كل ما نظّفته بخيار النقل إلى مجلد التجهيز موجود هنا. الاستعادة تعيد العنصر إلى مكانه الأصلي تماماً. الحذف يزيله نهائياً.",
        ["restore"] = "استعادة المحدد",
        ["discard"] = "حذف المحدد نهائياً",
        ["refresh"] = "تحديث",
        ["discard.confirm"] = "لا يمكن التراجع. حذف نهائي؟",
        ["yes.discard"] = "حذف",
        ["col.staged"] = "وقت النقل",
        ["col.original"] = "المكان الأصلي",
        ["col.copy"] = "النسخة المجهزة",
        ["hero.label"] = "يمكنك استرجاعها بأمان",
        ["hero.sub"] = "{0} عنصر مصنف آمن جداً أو آمن. تنتقل أولاً إلى مجلد التجهيز لتتمكن من التراجع.",
        ["hero.empty"] = "افحص لترى كم مساحة يمكنك استرجاعها بأمان.",
        ["hero.none"] = "لم يُعثر على شيء مصنف آمن. قرصك بحالة جيدة.",
        ["hero.button"] = "تنظيف العناصر الآمنة",
        ["band.VerySafe"] = "آمن جداً",
        ["band.Safe"] = "آمن",
        ["band.Caution"] = "حذر",
        ["band.Risky"] = "خطر",
        ["src.downloads"] = "التنزيلات",
        ["src.desktop"] = "سطح المكتب",
        ["src.big-files"] = "ملفات كبيرة",
        ["src.old-files"] = "ملفات قديمة",
        ["src.empty-folders"] = "مجلدات فارغة",
        ["src.duplicates"] = "نسخ مطابقة",
        ["src.similar-pics"] = "صور مشابهة",
        ["src.screenshots"] = "لقطات شاشة",
        ["src.leftovers"] = "بقايا تطبيقات",
        ["src.system-junk"] = "ذاكرة مؤقتة وسجلات",
        ["src.known-junk"] = "مخلفات معروفة",
        ["src.disk-map"] = "خريطة القرص",
        ["status.items"] = "{0} عنصر، {1}",
        ["status.result"] = "تم تنظيف {0}، فشل {1}، تحرر {2}",
        ["status.undo"] = " (يمكن التراجع من مجلد التجهيز)",
        ["status.cancelled"] = "أُلغي",
        ["status.scanfailed"] = "فشل الفحص: {0}",
        ["progress.done"] = "تم",
        ["progress.failed"] = "فشل",
        ["confirm.summary"] = "{0} عنصر، {1}",
        ["diskmap"] = "خريطة القرص",
        ["diskmap.title"] = "خريطة القرص",
        ["diskmap.folder"] = "المجلد:",
        ["diskmap.scan"] = "فحص المجلد",
        ["diskmap.up"] = "أعلى",
        ["diskmap.open"] = "فتح المجلد",
        ["diskmap.stage"] = "تنظيف المحدد...",
        ["diskmap.scanning"] = "جارٍ الفحص... {0} ملف حتى الآن",
        ["diskmap.done"] = "{0} في {1} ملف. اضغط مرتين على مربع لفتحه.",
        ["diskmap.help"] = "كلما كبر المربع زادت المساحة. المربعات الأخضر المزرق والأزرق والكهرماني والأحمر قيّمها الفحص. المربعات الرمادية غير مقيّمة: القرار لك، ويظهر تحذير دائماً قبل التنظيف.",
        ["diskmap.empty"] = "لا شيء هنا.",
        ["col.name"] = "الاسم",
        ["col.share"] = "النسبة",
        ["diskmap.unrated"] = "غير مقيّم",
        ["confirm.cloud"] = "{0} عنصر داخل مجلدات مزامنة سحابية. حذفها قد يزيلها من أجهزتك الأخرى ومن الإنترنت أيضاً.",
        ["detail.pick"] = "اضغط على صف لترى ما هو وماذا يحدث إن حذفته.",
        ["detail.what"] = "ما هو",
        ["detail.if"] = "إن حذفته",
        ["treemap.help"] = "أين توجد المساحة القابلة للاسترداد. كلما كبر المربع كبر العنصر. اللون هو درجة الأمان: أخضر مزرق آمن جداً، أزرق آمن، كهرماني حذر، أحمر خطر.",
    };

    public static string F(string key, params object[] args)
    {
        var text = T(key);
        for (var i = 0; i < args.Length; i++)
        {
            text = text.Replace("{" + i + "}", args[i]?.ToString() ?? string.Empty);
        }
        return text;
    }

    /// <summary>Band or source id shown in the UI language. Unknown ids come back as they are.</summary>
    public static string Band(string band) => T("band." + band) is var t && t != "band." + band ? t : band;
    public static string Source(string id) => T("src." + id) is var t && t != "src." + id ? t : id;

    public static string T(string key)
    {
        var table = CurrentLanguage == "ar" ? Ar : En;
        return table.TryGetValue(key, out var value) ? value : En.TryGetValue(key, out var fallback) ? fallback : key;
    }
}
