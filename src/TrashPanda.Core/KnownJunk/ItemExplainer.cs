using TrashPanda.Core.Models;

namespace TrashPanda.Core.KnownJunk;

/// <summary>Plain-language explanation of one list row: what it is and what happens if it is deleted.</summary>
public sealed record Explanation(string Title, string What, string IfDeleted);

public static class ItemExplainer
{
    /// <summary>Known-junk rows get their own text. Everything else gets honest generic text for its category.</summary>
    public static Explanation For(ClutterItem item, string lang)
    {
        var baseText = ForCategory(item, lang);
        if (item.CloudProvider is not { } provider)
        {
            return baseText;
        }
        var note = lang == "ar"
            ? $" هذا المجلد تتم مزامنته مع {provider}: الحذف هنا يحذفه عادة من أجهزتك الأخرى ومن الإنترنت أيضاً."
            : $" This folder syncs with {provider}: deleting here usually deletes it on your other devices and online too.";
        return baseText with { IfDeleted = baseText.IfDeleted + note };
    }

    private static Explanation ForCategory(ClutterItem item, string lang)
    {
        var known = KnownJunkCatalog.Find(item.KnownJunkId);
        if (known is not null)
        {
            return new Explanation(known.Title(lang), known.What(lang), known.IfDeleted(lang));
        }
        var ar = lang == "ar";
        return item.Category switch
        {
            ClutterCategory.EmptyFolder => new(ar ? "مجلد فارغ" : "Empty folder",
                ar ? "مجلد لا يحتوي على أي ملف." : "A folder with no files inside.",
                ar ? "لا يضيع شيء. قد يعيد تطبيق إنشاءه إن احتاجه." : "Nothing is lost. An app may recreate it if it needs it."),
            ClutterCategory.DownloadBuildup => new(ar ? "ملف في التنزيلات" : "File in Downloads",
                ar ? "شيء نزّلته ولم تنقله إلى مكان آخر." : "Something you downloaded and never moved elsewhere.",
                ar ? "يضيع الملف إن لم تكن لديك نسخة. المثبّتات يمكن تنزيلها من جديد عادة." : "The file is gone unless you have another copy. Installers can usually be downloaded again."),
            ClutterCategory.DesktopClutter => new(ar ? "ملف على سطح المكتب" : "File on the Desktop",
                ar ? "عنصر تركته على سطح المكتب." : "An item left on your Desktop.",
                ar ? "قد يكون شيئاً تستخدمه. راجعه قبل الحذف." : "It might be something you use. Look before deleting."),
            ClutterCategory.BigFile => new(ar ? "ملف كبير" : "Large file",
                ar ? "ملف يأخذ مساحة كبيرة. الحجم وحده لا يعني أنه غير مهم." : "A file that takes a lot of space. Size alone does not mean it is unimportant.",
                ar ? "تفقد الملف إن لم تكن لديك نسخة. افتحه وتأكد أولاً." : "You lose the file unless you have a copy. Open it and check first."),
            ClutterCategory.OldFile => new(ar ? "ملف قديم" : "Old file",
                ar ? "ملف لم يتغير منذ وقت طويل." : "A file that has not changed in a long time.",
                ar ? "قد يكون وثيقة قديمة تحتاجها يوماً. راجعه أولاً." : "It may be an old document you still need one day. Check first."),
            ClutterCategory.DuplicateFile => new(ar ? "نسخة مطابقة" : "Exact duplicate",
                ar ? "ملف له نسخة أخرى مطابقة له تماماً." : "A file with another byte-for-byte identical copy.",
                ar ? "تبقى النسخة الأخرى. تأكد أنك لا تحذف جميع النسخ." : "The other copy stays. Make sure you do not remove every copy."),
            ClutterCategory.SimilarPic => new(ar ? "صورة مشابهة" : "Similar picture",
                ar ? "صورة تشبه صورة أخرى كثيراً، مثل لقطة مكررة." : "A picture that looks almost the same as another one, like a repeated shot.",
                ar ? "قد تختلف الصورتان بتفصيل تهمك. قارن بينهما أولاً." : "The two may differ in a detail you care about. Compare them first."),
            ClutterCategory.ScreenshotPile => new(ar ? "لقطة شاشة" : "Screenshot",
                ar ? "لقطة شاشة أو تسجيل شاشة." : "A screenshot or screen recording.",
                ar ? "تفقد اللقطة إن كنت تحتاجها كدليل أو ذكرى." : "You lose it if you need it as proof or a memory."),
            ClutterCategory.UninstallLeftover => new(ar ? "بقايا تطبيق محذوف" : "Leftover from an uninstalled app",
                ar ? "مجلد ما زال موجوداً بعد حذف التطبيق صاحبه." : "A folder still here after its app was removed.",
                ar ? "عادة لا شيء. قد تكون فيه إعدادات أو ملفات حفظ إن أعدت تثبيت التطبيق." : "Usually nothing. It may hold settings or save files if you reinstall the app."),
            ClutterCategory.CacheOrLog => new(ar ? "ذاكرة مؤقتة أو سجل" : "Cache or log",
                ar ? "ملفات يكتبها تطبيق لتسريع عمله أو لتسجيل ما حدث." : "Files an app writes to run faster or record what happened.",
                ar ? "يعيد التطبيق بناءها. قد يكون أبطأ مرة واحدة." : "The app rebuilds them. It may be slower once."),
            ClutterCategory.TrashContents => new(ar ? "في سلة المحذوفات" : "Already in the Trash",
                ar ? "عنصر حذفته سابقاً وينتظر في السلة." : "Something you already deleted that is waiting in the Trash.",
                ar ? "يزول نهائياً من سلة المحذوفات." : "It is gone for good from the Trash."),
            ClutterCategory.DevArtifact => new(ar ? "مجلد مشروع قابل لإعادة البناء" : "Rebuildable project folder",
                ar ? "مجلد يولّده أحد أدوات التطوير من ملفات المشروع." : "A folder a developer tool generates from the project's files.",
                ar ? "يعيد الأمر المناسب في المشروع إنشاءه. الكود نفسه لا يتأثر." : "The project's own command recreates it. Your code is not touched."),
            _ => new(item.Category.ToString(), string.Empty, string.Empty),
        };
    }
}
