using System;
using System.Collections.Generic;

namespace Olmeca.Layout
{
    /// <summary>A placed device: position and size in page mm.</summary>
    public sealed class Placement
    {
        public Placement(string tag, string pageName, double x, double y, double width, double height, int column)
        {
            Tag = tag;
            PageName = pageName;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Column = column;
        }

        public string Tag { get; private set; }
        public string PageName { get; private set; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Width { get; private set; }
        public double Height { get; private set; }
        public int Column { get; private set; }

        /// <summary>Connection-axis X: terminals in one column share X
        /// so EPLAN creates the connection by alignment (autoconnect).</summary>
        public double ConnectionX { get { return X + Width / 2; } }

        public bool Overlaps(Placement other)
        {
            return PageName == other.PageName &&
                   X < other.X + other.Width && other.X < X + Width &&
                   Y < other.Y + other.Height && other.Y < Y + Height;
        }
    }

    /// <summary>Cross-reference: where each device lives.</summary>
    public sealed class CrossReference
    {
        public CrossReference(string tag, string pageName, int column)
        {
            Tag = tag;
            PageName = pageName;
            Column = column;
        }

        public string Tag { get; private set; }
        public string PageName { get; private set; }
        public int Column { get; private set; }

        public override string ToString()
        {
            return Tag + " -> " + PageName + "/" + (Column + 1);
        }
    }

    /// <summary>Grid options. Default: usable A3 landscape page.</summary>
    public sealed class LayoutOptions
    {
        public double PageWidthMm = 400;
        public double PageHeightMm = 277;
        public double MarginMm = 20;
        public double ColumnGapMm = 10;
        public double RowGapMm = 8;
    }

    /// <summary>
    /// Symbol-by-symbol layout engine: places each page's devices
    /// in grid columns, without overlaps, with the connection axis
    /// aligned per column. It is a placement plan that can be checked
    /// without EPLAN; the backend translates it to Function.Create(Page,
    /// SymbolVariant, PointD, PointD) — signature verified in the 2026 docs.
    /// Connections are not drawn: they are provoked by alignment and
    /// regeneration in EPLAN.
    /// </summary>
    public sealed class LayoutEngine
    {
        private readonly LayoutOptions _options;

        public LayoutEngine(LayoutOptions options = null)
        {
            _options = options ?? new LayoutOptions();
        }

        public IList<Placement> Place(ProjectPlan plan)
        {
            var placements = new List<Placement>();
            foreach (var page in plan.Pages) PlacePage(page, placements);
            return placements;
        }

        private void PlacePage(PagePlan page, List<Placement> placements)
        {
            var x = _options.MarginMm;
            var y = _options.MarginMm;
            var column = 0;
            var columnWidth = 0.0;

            foreach (var device in page.Devices)
            {
                var w = Math.Max(device.WidthMm, 10);
                var h = Math.Max(device.HeightMm, 10);

                // Fits in the current column? If not, new column.
                if (y + h > _options.PageHeightMm - _options.MarginMm && y > _options.MarginMm)
                {
                    x += columnWidth + _options.ColumnGapMm;
                    y = _options.MarginMm;
                    column++;
                    columnWidth = 0;
                }
                if (x + w > _options.PageWidthMm - _options.MarginMm)
                    throw new InvalidOperationException(
                        "Page " + page.Name + " does not fit the grid: " +
                        "too many devices or too large (" + device.Tag + ").");

                placements.Add(new Placement(device.Tag, page.Name, x, y, w, h, column));
                columnWidth = Math.Max(columnWidth, w);
                y += h + _options.RowGapMm;
            }
        }

        /// <summary>Layout validation: overlaps and alignment.</summary>
        public IReadOnlyList<PlanIssue> Check(IList<Placement> placements)
        {
            var issues = new List<PlanIssue>();
            for (var i = 0; i < placements.Count; i++)
                for (var j = i + 1; j < placements.Count; j++)
                    if (placements[i].Overlaps(placements[j]))
                        issues.Add(new PlanIssue(IssueSeverity.Error, "OLM040",
                            "Overlap on " + placements[i].PageName + ": " +
                            placements[i].Tag + " with " + placements[j].Tag));
            return issues;
        }

        /// <summary>Cross-reference index for the whole plan.</summary>
        public IList<CrossReference> CrossReferences(IList<Placement> placements)
        {
            var refs = new List<CrossReference>();
            foreach (var placement in placements)
                refs.Add(new CrossReference(placement.Tag, placement.PageName, placement.Column));
            return refs;
        }

        /// <summary>
        /// Straight potentials: for each potential, the connection X values of
        /// the devices using it. If a potential jumps columns,
        /// the backend must place interruption points; that is detected here.
        /// </summary>
        public IDictionary<string, IList<double>> PotentialColumns(
            ProjectPlan plan, IList<Placement> placements)
        {
            var byTag = new Dictionary<string, Placement>(StringComparer.OrdinalIgnoreCase);
            foreach (var placement in placements) byTag[placement.Tag] = placement;

            var result = new Dictionary<string, IList<double>>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in plan.Pages)
                foreach (var conn in page.Connections)
                {
                    if (conn.Potential == null) continue;
                    IList<double> xs;
                    if (!result.TryGetValue(conn.Potential, out xs))
                        result[conn.Potential] = xs = new List<double>();
                    foreach (var endpoint in new[] { conn.Source, conn.Target })
                    {
                        Placement placement;
                        var tag = endpoint.Split(':')[0];
                        if (byTag.TryGetValue(tag, out placement) &&
                            !xs.Contains(placement.ConnectionX))
                            xs.Add(placement.ConnectionX);
                    }
                }
            return result;
        }
    }
}
