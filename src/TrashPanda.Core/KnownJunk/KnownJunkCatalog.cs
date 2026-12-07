namespace TrashPanda.Core.KnownJunk;

/// <summary>One recognised kind of junk: what it is and what happens if it goes, in English and Arabic.</summary>
public sealed record KnownJunkEntry(
    string Id,
    string TitleEn, string TitleAr,
    string WhatEn, string WhatAr,
    string IfDeletedEn, string IfDeletedAr,
    int ScoreBonus,
    bool IsProjectArtifact = false)
{
    public string Title(string lang) => lang == "ar" ? TitleAr : TitleEn;
    public string What(string lang) => lang == "ar" ? WhatAr : WhatEn;
    public string IfDeleted(string lang) => lang == "ar" ? IfDeletedAr : IfDeletedEn;
}

/// <summary>
/// The known-junk database. Every entry is something an app or tool rebuilds or re-downloads by itself.
/// Anything not listed here is never recognised, so unknown folders are left alone by this source.
/// </summary>
public static class KnownJunkCatalog
{
    public static readonly IReadOnlyList<KnownJunkEntry> All = new KnownJunkEntry[]
    {
        new("node-modules", "node_modules folder", "مجلد node_modules",
            "Downloaded JavaScript packages for one project.", "حزم جافاسكربت التي تم تنزيلها لمشروع واحد.",
            "Nothing is lost. Run npm install (or yarn, pnpm) in that project and it comes back. Needs internet.", "لا تضيع أي بيانات. شغّل npm install داخل المشروع فيعود المجلد. يحتاج إلى إنترنت.",
            +25, true),
        new("python-cache", "Python cache folder", "مجلد ذاكرة بايثون المؤقتة",
            "Compiled bytecode and test caches Python writes next to your code.", "ملفات مترجمة ومؤقتة يكتبها بايثون بجانب الكود.",
            "Python rebuilds it the next time the code runs. Your code is not touched.", "يعيد بايثون بناءها عند تشغيل الكود. الكود نفسه لا يتأثر.",
            +30, true),
        new("rust-target", "Rust build output (target)", "ناتج بناء راست (target)",
            "Compiled output from cargo build, next to a Cargo.toml.", "ناتج تجميع cargo build بجانب ملف Cargo.toml.",
            "The next cargo build recompiles everything. It can take minutes.", "سيعيد cargo build التجميع كاملاً وقد يستغرق دقائق.",
            +25, true),
        new("dotnet-build", ".NET build output (bin, obj)", "ناتج بناء .NET (bin و obj)",
            "Compiled files that dotnet build writes next to a project file.", "ملفات مترجمة يكتبها dotnet build بجانب ملف المشروع.",
            "The next build recreates them. Your source code is not touched.", "يعيد البناء التالي إنشاءها. الكود المصدري لا يتأثر.",
            +25, true),
        new("js-build", "JavaScript build output", "ناتج بناء جافاسكربت",
            "Generated site or app files (dist, build, .next, .nuxt) next to a package.json.", "ملفات مولّدة للموقع أو التطبيق (dist وbuild و‎.next و‎.nuxt) بجانب package.json.",
            "Run the project's build command and it is generated again.", "شغّل أمر البناء للمشروع فتُولَّد من جديد.",
            +20, true),
        new("python-venv", "Python virtual environment", "بيئة بايثون الافتراضية",
            "A private copy of Python packages for one project (.venv or venv).", "نسخة خاصة من حزم بايثون لمشروع واحد (.venv أو venv).",
            "You must recreate it and reinstall packages. Only do this if you know the project's requirements.", "ستحتاج إلى إنشائها من جديد وإعادة تثبيت الحزم. افعل ذلك فقط إن كنت تعرف متطلبات المشروع.",
            +5, true),
        new("npm-cache", "npm download cache", "ذاكرة تنزيلات npm",
            "Copies of packages npm downloaded before.", "نسخ من الحزم التي نزّلها npm سابقاً.",
            "npm downloads packages again when needed. Installs are slower once.", "ينزّل npm الحزم من جديد عند الحاجة. التثبيت أبطأ مرة واحدة.",
            +30),
        new("yarn-cache", "Yarn download cache", "ذاكرة تنزيلات Yarn",
            "Copies of packages Yarn downloaded before.", "نسخ من الحزم التي نزّلها Yarn سابقاً.",
            "Yarn downloads them again when needed.", "ينزّلها Yarn من جديد عند الحاجة.",
            +30),
        new("pnpm-store", "pnpm package store", "مخزن حزم pnpm",
            "The shared store pnpm links project packages from.", "المخزن المشترك الذي يربط pnpm حزم المشاريع منه.",
            "Projects using it will re-download packages on the next install.", "ستعيد المشاريع التي تستخدمه تنزيل الحزم عند التثبيت التالي.",
            +20),
        new("pip-cache", "pip download cache", "ذاكرة تنزيلات pip",
            "Copies of Python packages pip downloaded before.", "نسخ من حزم بايثون التي نزّلها pip سابقاً.",
            "pip downloads packages again when needed.", "ينزّل pip الحزم من جديد عند الحاجة.",
            +30),
        new("nuget-packages", "NuGet package folder", "مجلد حزم NuGet",
            "Packages .NET projects restored from NuGet.", "حزم استعادتها مشاريع .NET من NuGet.",
            "Projects restore them again on the next build. Needs internet.", "تستعيدها المشاريع في البناء التالي. يحتاج إلى إنترنت.",
            +15),
        new("cargo-cache", "Cargo download cache", "ذاكرة تنزيلات Cargo",
            "Downloaded Rust crates.", "حزم راست التي تم تنزيلها.",
            "Cargo downloads them again on the next build.", "ينزّلها Cargo من جديد في البناء التالي.",
            +20),
        new("gradle-cache", "Gradle cache", "ذاكرة Gradle",
            "Downloaded libraries and build caches for Gradle and Android projects.", "مكتبات وذاكرة بناء لمشاريع Gradle وأندرويد.",
            "The next build downloads and rebuilds what it needs. The first build is slow.", "سينزّل البناء التالي ويعيد بناء ما يحتاجه. أول بناء أبطأ.",
            +20),
        new("maven-repo", "Maven local repository", "مستودع Maven المحلي",
            "Java libraries Maven downloaded.", "مكتبات جافا التي نزّلها Maven.",
            "Maven downloads them again. Libraries you installed by hand into it would be lost.", "ينزّلها Maven من جديد. المكتبات التي ثبّتّها يدوياً فيه ستضيع.",
            +10),
        new("go-cache", "Go build cache", "ذاكرة بناء Go",
            "Compiled pieces Go reuses between builds.", "أجزاء مترجمة يعيد Go استخدامها بين البنائات.",
            "Go recompiles when needed.", "يعيد Go التجميع عند الحاجة.",
            +30),
        new("browser-cache", "Browser cache", "ذاكرة المتصفح المؤقتة",
            "Copies of pictures and pages your browser saved to load sites faster.", "نسخ من الصور والصفحات يحفظها المتصفح لتسريع التحميل.",
            "Sites load a bit slower once. Logins, bookmarks and history are not in the cache. Close the browser first.", "تُحمَّل المواقع أبطأ قليلاً مرة واحدة. تسجيل الدخول والمفضلة والسجل ليست في هذه الذاكرة. أغلق المتصفح أولاً.",
            +30),
        new("windows-crash-dumps", "Windows crash dumps", "تقارير تعطل ويندوز",
            "Memory snapshots saved when an app crashed.", "لقطات من الذاكرة حُفظت عند تعطل تطبيق.",
            "Only useful to a developer debugging that crash.", "تفيد فقط المطوّر الذي يصلح ذلك التعطل.",
            +30),
        new("windows-shader-cache", "Graphics shader cache", "ذاكرة تظليل الرسوميات",
            "Compiled graphics code for games and apps.", "كود رسوميات مترجم للألعاب والتطبيقات.",
            "Games may stutter slightly the first time while it is rebuilt.", "قد تتقطع الألعاب قليلاً أول مرة أثناء إعادة بنائها.",
            +25),
        new("windows-inet-cache", "Windows web cache", "ذاكرة الويب في ويندوز",
            "Temporary internet files from Edge, Internet Explorer and apps that use Windows web parts.", "ملفات إنترنت مؤقتة من Edge وبعض التطبيقات.",
            "They are downloaded again when needed.", "تُنزَّل من جديد عند الحاجة.",
            +25),
        new("windows-error-reports", "Windows error reports", "تقارير أخطاء ويندوز",
            "Reports Windows saved about app problems.", "تقارير حفظها ويندوز عن مشاكل التطبيقات.",
            "Nothing breaks. You lose the history of past crash reports.", "لا يتعطل شيء. تفقد سجل تقارير التعطل السابقة.",
            +25),
        new("windows-old", "Previous Windows installation (Windows.old)", "نسخة ويندوز السابقة (Windows.old)",
            "Files from your last Windows version, kept so you can roll back after an upgrade.", "ملفات إصدار ويندوز السابق، محفوظة للتراجع بعد الترقية.",
            "You can no longer roll back to the old Windows. Windows deletes it by itself after about 10 days. Needs admin rights.", "لن تستطيع الرجوع إلى ويندوز القديم. يحذفه ويندوز تلقائياً بعد نحو 10 أيام. يحتاج إلى صلاحيات المدير.",
            -10),
    };

    private static readonly Dictionary<string, KnownJunkEntry> ById = All.ToDictionary(e => e.Id, StringComparer.Ordinal);

    public static KnownJunkEntry? Find(string? id) => id is not null && ById.TryGetValue(id, out var entry) ? entry : null;
}
