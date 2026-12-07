namespace TrashPanda.Core.Treemap;

/// <summary>Squarified treemap layout: blocks stay close to square so small ones are still clickable.</summary>
public static class TreemapLayout
{
    public sealed record Cell(int Index, double X, double Y, double Width, double Height);

    /// <summary>Sizes must be sorted biggest first. Zero or negative sizes get no cell.</summary>
    public static IReadOnlyList<Cell> Squarify(IReadOnlyList<long> sizes, double x, double y, double width, double height)
    {
        var cells = new List<Cell>();
        var indexes = Enumerable.Range(0, sizes.Count).Where(i => sizes[i] > 0).ToList();
        var total = indexes.Sum(i => (double)sizes[i]);
        if (indexes.Count == 0 || width <= 0 || height <= 0 || total <= 0)
        {
            return cells;
        }
        var scale = width * height / total;
        var areas = indexes.Select(i => sizes[i] * scale).ToList();

        double rx = x, ry = y, rw = width, rh = height;
        var start = 0;
        while (start < indexes.Count)
        {
            var side = Math.Min(rw, rh);
            var end = start + 1;
            var rowSum = areas[start];
            var worst = Worst(areas, start, end, rowSum, side);
            while (end < indexes.Count)
            {
                var nextSum = rowSum + areas[end];
                var nextWorst = Worst(areas, start, end + 1, nextSum, side);
                if (nextWorst > worst)
                {
                    break;
                }
                rowSum = nextSum;
                worst = nextWorst;
                end++;
            }

            if (rw >= rh)
            {
                var colWidth = rowSum / rh;
                var cy = ry;
                for (var k = start; k < end; k++)
                {
                    var h = areas[k] / colWidth;
                    cells.Add(new Cell(indexes[k], rx, cy, colWidth, h));
                    cy += h;
                }
                rx += colWidth;
                rw -= colWidth;
            }
            else
            {
                var rowHeight = rowSum / rw;
                var cx = rx;
                for (var k = start; k < end; k++)
                {
                    var w = areas[k] / rowHeight;
                    cells.Add(new Cell(indexes[k], cx, ry, w, rowHeight));
                    cx += w;
                }
                ry += rowHeight;
                rh -= rowHeight;
            }
            start = end;
        }
        return cells;
    }

    private static double Worst(List<double> areas, int start, int end, double sum, double side)
    {
        var max = double.MinValue;
        var min = double.MaxValue;
        for (var i = start; i < end; i++)
        {
            max = Math.Max(max, areas[i]);
            min = Math.Min(min, areas[i]);
        }
        var s2 = side * side;
        var sum2 = sum * sum;
        return Math.Max(s2 * max / sum2, sum2 / (s2 * min));
    }
}
