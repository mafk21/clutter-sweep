namespace ClutterSweep.Tests;

/// <summary>A disposable temp directory tree for filesystem-touching tests.</summary>
public sealed class TempTree : IDisposable
{
    public string Root { get; }

    public TempTree()
    {
        Root = Path.Combine(Path.GetTempPath(), "cluttersweep-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Dir(params string[] parts)
    {
        var path = Path.Combine(new[] { Root }.Concat(parts).ToArray());
        Directory.CreateDirectory(path);
        return path;
    }

    public string File(string relativePath, long sizeBytes = 10, int ageDays = 0)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, new byte[sizeBytes]);
        if (ageDays > 0)
        {
            var when = DateTime.UtcNow - TimeSpan.FromDays(ageDays);
            System.IO.File.SetLastWriteTimeUtc(path, when);
            System.IO.File.SetLastAccessTimeUtc(path, when);
        }
        return path;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (Exception)
        {
            // temp cleanup best-effort
        }
    }
}
