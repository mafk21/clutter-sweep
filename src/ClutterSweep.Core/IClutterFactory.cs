using ClutterSweep.Core.Models;

namespace ClutterSweep.Core;

/// <summary>
/// A pluggable clutter source, the same role BCU's IUninstallerFactory plays for app sources.
/// Adding a new source means implementing this interface and registering it; the engine never changes.
/// </summary>
public interface IClutterFactory
{
    /// <summary>Stable machine id, e.g. "downloads".</summary>
    string Id { get; }

    /// <summary>Human name for the filter UI, e.g. "Downloads buildup".</summary>
    string DisplayName { get; }

    Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default);
}
