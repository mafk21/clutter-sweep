using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Treemap;

/// <summary>One rectangle of the drive treemap.</summary>
public sealed record TreemapSlice(
    string Path,
    string Label,
    long SizeBytes,
    double X,
    double Y,
    double Width,
    double Height,
    SafetyBand Band);

/// <summary>
/// Slice-and-dice treemap layout: top items by size, the long tail lumped into
/// "Everything else", split direction alternating each level. Same idea as the
/// treemap BCU ships: you SEE where the space went.
/// </summary>
public static class TreemapBuilder
{
    public const string OtherLabel = "Everything else";

    public static IReadOnlyList<TreemapSlice> Build(IReadOnlyList<ClutterItem> items, double width, double height, int maxSlices = 40)
    {
        if (width <= 0 || height <= 0 || items.Count == 0)
        {
            return Array.Empty<TreemapSlice>();
        }

        var sorted = items.Where(i => i.SizeBytes > 0).OrderByDescending(i => i.SizeBytes).ToList();
        if (sorted.Count == 0)
        {
            return Array.Empty<TreemapSlice>();
        }

        List<(string Path, string Label, long Size, SafetyBand Band)> slices;
        if (sorted.Count > maxSlices)
        {
            slices = sorted.Take(maxSlices - 1)
                .Select(i => (i.Path, System.IO.Path.GetFileName(i.Path), i.SizeBytes, i.Band))
                .ToList();
            slices.Add((string.Empty, OtherLabel, sorted.Skip(maxSlices - 1).Sum(i => i.SizeBytes), SafetyBand.Caution));
        }
        else
        {
            slices = sorted.Select(i => (i.Path, System.IO.Path.GetFileName(i.Path), i.SizeBytes, i.Band)).ToList();
        }

        var result = new List<TreemapSlice>();
        Layout(slices, 0, 0, width, height, horizontal: true, result);
        return result;
    }

    private static void Layout(
        List<(string Path, string Label, long Size, SafetyBand Band)> slices,
        double x, double y, double width, double height, bool horizontal,
        List<TreemapSlice> result)
    {
        if (slices.Count == 0 || width <= 0 || height <= 0)
        {
            return;
        }
        if (slices.Count == 1)
        {
            var only = slices[0];
            result.Add(new TreemapSlice(only.Path, only.Label, only.Size, x, y, width, height, only.Band));
            return;
        }

        var total = slices.Sum(s => s.Size);
        var half = total / 2.0;
        var running = 0L;
        var splitIndex = 0;
        for (var i = 0; i < slices.Count - 1; i++)
        {
            running += slices[i].Size;
            splitIndex = i + 1;
            if (running >= half)
            {
                break;
            }
        }

        var firstSize = slices.Take(splitIndex).Sum(s => s.Size);
        var fraction = total == 0 ? 0.5 : (double)firstSize / total;

        var first = slices.Take(splitIndex).ToList();
        var second = slices.Skip(splitIndex).ToList();

        if (horizontal)
        {
            var w1 = width * fraction;
            Layout(first, x, y, w1, height, !horizontal, result);
            Layout(second, x + w1, y, width - w1, height, !horizontal, result);
        }
        else
        {
            var h1 = height * fraction;
            Layout(first, x, y, width, h1, !horizontal, result);
            Layout(second, x, y + h1, width, height - h1, !horizontal, result);
        }
    }
}
