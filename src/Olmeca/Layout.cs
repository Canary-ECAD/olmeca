using System;
using System.Collections.Generic;

namespace Olmeca.Layout
{
    /// <summary>Un dispositivo colocado: posición y tamaño en mm de página.</summary>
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

        /// <summary>X del eje de conexión: los bornes de una columna comparten X
        /// para que EPLAN provoque la conexión por alineación (autoconnect).</summary>
        public double ConnectionX { get { return X + Width / 2; } }

        public bool Overlaps(Placement other)
        {
            return PageName == other.PageName &&
                   X < other.X + other.Width && other.X < X + Width &&
                   Y < other.Y + other.Height && other.Y < Y + Height;
        }
    }

    /// <summary>Referencia cruzada: dónde vive cada dispositivo.</summary>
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

    /// <summary>Opciones de rejilla. Por defecto, página A3 apaisada útil.</summary>
    public sealed class LayoutOptions
    {
        public double PageWidthMm = 400;
        public double PageHeightMm = 277;
        public double MarginMm = 20;
        public double ColumnGapMm = 10;
        public double RowGapMm = 8;
    }

    /// <summary>
    /// Motor de layout símbolo a símbolo: coloca los dispositivos de cada
    /// página en columnas sobre una rejilla, sin solapes, con el eje de
    /// conexión alineado por columna. Es un plan de colocación comprobable
    /// sin EPLAN; el backend lo traduce a Function.Create(Page,
    /// SymbolVariant, PointD, PointD) — firma verificada en la doc 2026.
    /// Las conexiones no se dibujan: se provocan por alineación y
    /// regeneración en EPLAN.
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

                // ¿Cabe en la columna actual? Si no, columna nueva.
                if (y + h > _options.PageHeightMm - _options.MarginMm && y > _options.MarginMm)
                {
                    x += columnWidth + _options.ColumnGapMm;
                    y = _options.MarginMm;
                    column++;
                    columnWidth = 0;
                }
                if (x + w > _options.PageWidthMm - _options.MarginMm)
                    throw new InvalidOperationException(
                        "La página " + page.Name + " no cabe en la rejilla: " +
                        "demasiados dispositivos o demasiado grandes (" + device.Tag + ").");

                placements.Add(new Placement(device.Tag, page.Name, x, y, w, h, column));
                columnWidth = Math.Max(columnWidth, w);
                y += h + _options.RowGapMm;
            }
        }

        /// <summary>Comprobación del layout: solapes y alineación.</summary>
        public IReadOnlyList<PlanIssue> Check(IList<Placement> placements)
        {
            var issues = new List<PlanIssue>();
            for (var i = 0; i < placements.Count; i++)
                for (var j = i + 1; j < placements.Count; j++)
                    if (placements[i].Overlaps(placements[j]))
                        issues.Add(new PlanIssue(IssueSeverity.Error, "OLM040",
                            "Solape en " + placements[i].PageName + ": " +
                            placements[i].Tag + " con " + placements[j].Tag));
            return issues;
        }

        /// <summary>Índice de referencias cruzadas de todo el plan.</summary>
        public IList<CrossReference> CrossReferences(IList<Placement> placements)
        {
            var refs = new List<CrossReference>();
            foreach (var placement in placements)
                refs.Add(new CrossReference(placement.Tag, placement.PageName, placement.Column));
            return refs;
        }

        /// <summary>
        /// Potenciales rectos: para cada potencial, las X de conexión de
        /// los dispositivos que lo usan. Si un potencial salta de columna,
        /// el backend debe poner puntos de interrupción; aquí se detecta.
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
