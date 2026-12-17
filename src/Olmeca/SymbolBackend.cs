using System;
using System.Collections.Generic;
using Olmeca.Layout;

namespace Olmeca.Execution
{
    /// <summary>Catalog entry: which symbol a device kind maps to.</summary>
    public sealed class SymbolCatalogEntry
    {
        public SymbolCatalogEntry(string kind, string library, string symbolName, int variant)
        {
            Kind = kind;
            Library = library;
            SymbolName = symbolName;
            Variant = variant;
        }

        public string Kind { get; private set; }
        public string Library { get; private set; }
        public string SymbolName { get; private set; }
        public int Variant { get; private set; }

        public override string ToString()
        {
            return Library + ":" + SymbolName + "/v" + Variant;
        }
    }

    /// <summary>
    /// Replaceable device-kind-to-symbol catalog, same discipline as
    /// <see cref="MacroCatalog"/>: catalog is data, not code, and a kind with
    /// no entry fails loudly instead of being guessed.
    ///
    /// <see cref="Default"/> is a CONTRACT, not a deliverable: it maps every
    /// kind the builders emit (the SmartPanel example kinds, including the
    /// plc_di16/plc_do16 card kinds) to a symbol of the same name in an
    /// "OLMECA" library, variant 0. No such library ships with Olmeca.
    /// Point the entries at the symbol library the project actually uses
    /// (name and variant per kind) before running against real EPLAN.
    /// </summary>
    public sealed class SymbolCatalog
    {
        private readonly Dictionary<string, SymbolCatalogEntry> _entries =
            new Dictionary<string, SymbolCatalogEntry>(StringComparer.OrdinalIgnoreCase);

        public int Count { get { return _entries.Count; } }

        public SymbolCatalog Add(string kind, string library, string symbolName, int variant = 0)
        {
            if (string.IsNullOrEmpty(kind)) throw new ArgumentException("kind");
            if (string.IsNullOrEmpty(library)) throw new ArgumentException("library");
            if (string.IsNullOrEmpty(symbolName)) throw new ArgumentException("symbolName");
            _entries[kind] = new SymbolCatalogEntry(kind, library, symbolName, variant);
            return this;
        }

        public bool TryGet(string kind, out SymbolCatalogEntry entry)
        {
            return _entries.TryGetValue(kind ?? "", out entry);
        }

        public static SymbolCatalog Default()
        {
            var catalog = new SymbolCatalog();
            foreach (var kind in new[]
            {
                // Distribution / power
                "main_breaker", "power_meter", "line_breaker", "earth_bar",
                // Motor starter
                "motor_breaker", "fuses", "thermal_relay", "contactor",
                "timer", "vfd", "motor",
                // PLC
                "plc_di16", "plc_do16", "plc_di", "plc_do", "plc_channel",
                // Terminals
                "terminal_strip", "terminal",
                // Door: signalling and selector
                "lamp_power", "lamp_running", "lamp_fault",
                "selector_man_0_auto", "pushbutton_start", "pushbutton_stop",
                "emergency_stop"
            })
                catalog.Add(kind, "OLMECA", kind, 0);
            return catalog;
        }
    }

    /// <summary>
    /// One function creation: a placed device resolved through the symbol
    /// catalog. This is what <see cref="ISymbolHost.CreateFunction"/>
    /// translates to Function.Create(Page, SymbolVariant, PointD, PointD)
    /// plus tag/structure, property and article assignment. The plan and
    /// this operation know nothing about EPLAN types.
    /// </summary>
    public sealed class SymbolOperation
    {
        public SymbolOperation(string pageName, string tag, string kind,
            SymbolCatalogEntry symbol, double xMm, double yMm, double connectionXMm,
            int column, string structure, string partNumber,
            IDictionary<string, string> properties)
        {
            PageName = pageName;
            Tag = tag;
            Kind = kind;
            Symbol = symbol;
            X = xMm;
            Y = yMm;
            ConnectionX = connectionXMm;
            Column = column;
            Structure = structure;
            PartNumber = partNumber;
            Properties = properties == null
                ? new Dictionary<string, string>()
                : new Dictionary<string, string>(properties);
        }

        public string PageName { get; private set; }
        public string Tag { get; private set; }
        public string Kind { get; private set; }
        public SymbolCatalogEntry Symbol { get; private set; }
        public double X { get; private set; }
        public double Y { get; private set; }

        /// <summary>Connection axis of the placement column; terminals align
        /// on it so autoconnect + regeneration provokes the connection.</summary>
        public double ConnectionX { get; private set; }
        public int Column { get; private set; }

        /// <summary>Structure derived from the tag ("=MOTOR1-Q1" -> "=MOTOR1",
        /// "+FLD-M1" -> "+FLD"); null when the tag carries none.</summary>
        public string Structure { get; private set; }

        /// <summary>Article from the plan, when one was resolved; else null.</summary>
        public string PartNumber { get; private set; }
        public IDictionary<string, string> Properties { get; private set; }

        public override string ToString()
        {
            return "CreateFunction " + Tag + " (" + Kind + ") " + Symbol +
                   " on page " + PageName + " at (" + X + ", " + Y + ")" +
                   (Structure != null ? " (" + Structure + ")" : "") +
                   (PartNumber != null ? " article " + PartNumber : "");
        }
    }

    /// <summary>
    /// What the symbol-by-symbol backend needs from the EPLAN host. The real
    /// adapter implements it with Function.Create, property/article
    /// assignment, connection regeneration and cross-reference text; tests
    /// use <see cref="InMemorySymbolHost"/>. No real host exists yet: that
    /// implementation is behind the real-EPLAN gate (see ROADMAP Sprint 12),
    /// for 2026 and 2027 alike.
    /// </summary>
    public interface ISymbolHost
    {
        bool PageExists(string pageName);
        void EnsurePage(string pageName, PageRole role);

        /// <summary>Idempotence probes, read before anything is written.</summary>
        bool StructureExists(string structure);
        bool TagExists(string tag);

        /// <summary>Create one function on its page with tag, kind, symbol,
        /// properties and article from the operation.</summary>
        void CreateFunction(SymbolOperation operation);

        /// <summary>Regenerate connections on a page after placement, so
        /// aligned terminals become connections. Connections are provoked,
        /// never drawn.</summary>
        void RegenerateConnections(string pageName);

        /// <summary>Apply cross-reference text where EPLAN does not generate
        /// it itself.</summary>
        void ApplyCrossReferences(IList<CrossReference> references);
    }

    /// <summary>
    /// A potential whose devices do not share one connection axis: it jumps
    /// columns (or pages) and needs interruption points in the real backend.
    /// Detected and marked here; placing them is the real host's job.
    /// </summary>
    public sealed class PotentialJump
    {
        public PotentialJump(string potential, IList<double> connectionXs, IList<string> pages)
        {
            Potential = potential;
            ConnectionXs = connectionXs;
            Pages = pages;
        }

        public string Potential { get; private set; }
        public IList<double> ConnectionXs { get; private set; }
        public IList<string> Pages { get; private set; }

        public override string ToString()
        {
            return "Potential " + Potential + " jumps columns (connection X: " +
                   string.Join(", ", ConnectionXs) + "; pages: " +
                   string.Join(", ", Pages) + ") — needs interruption points";
        }
    }

    /// <summary>
    /// Planned connections checked against placement alignment. Every
    /// ConnectionPlan must have both endpoints placed (OLM041, error);
    /// endpoints sharing a column must share the ConnectionX axis or
    /// autoconnect cannot provoke the connection (OLM042, warning — mixed
    /// device widths in one column shift the axis, see Sprint 4);
    /// connections across columns are not errors, they are listed and their
    /// potential is marked for interruption points.
    /// </summary>
    public sealed class SymbolConnectionReport
    {
        public SymbolConnectionReport()
        {
            Issues = new List<PlanIssue>();
            CrossColumnConnections = new List<string>();
            InterruptionPoints = new List<PotentialJump>();
        }

        public int PlannedCount { get; internal set; }
        public int AlignedCount { get; internal set; }
        public IList<PlanIssue> Issues { get; private set; }
        public IList<string> CrossColumnConnections { get; private set; }
        public IList<PotentialJump> InterruptionPoints { get; private set; }

        public bool HasErrors
        {
            get
            {
                foreach (var issue in Issues)
                    if (issue.Severity == IssueSeverity.Error) return true;
                return false;
            }
        }
    }

    /// <summary>Result of executing (or simulating) a plan symbol-by-symbol.</summary>
    public sealed class SymbolExecutionReport
    {
        public SymbolExecutionReport(bool dryRun)
        {
            DryRun = dryRun;
            Actions = new List<string>();
            Skipped = new List<string>();
            Operations = new List<SymbolOperation>();
            CrossReferences = new List<CrossReference>();
            Connections = new SymbolConnectionReport();
        }

        public bool DryRun { get; private set; }
        public IList<string> Actions { get; private set; }
        public IList<string> Skipped { get; private set; }

        /// <summary>Functions created, or that would be created in dry_run.
        /// Skipped (already existing) devices are not in here.</summary>
        public IList<SymbolOperation> Operations { get; private set; }
        public IList<CrossReference> CrossReferences { get; private set; }
        public SymbolConnectionReport Connections { get; internal set; }

        public int CreatedCount { get { return Operations.Count; } }
    }

    /// <summary>
    /// Executes a plan symbol-by-symbol: ProjectPlan + placements from the
    /// <see cref="LayoutEngine"/> become function creations through an
    /// <see cref="ISymbolHost"/>. Same contract as the macro backend:
    /// dry_run touches no host and only describes the work; regeneration
    /// does not duplicate (existing structure or tag is skipped and
    /// reported); a kind with no catalog symbol fails loudly before the
    /// host is touched at all. The program does not change between
    /// backends, only the backend choice does.
    /// </summary>
    public sealed class SymbolPlanExecutor
    {
        private const double AxisEpsilonMm = 0.001;

        private readonly SymbolCatalog _catalog;
        private readonly LayoutEngine _layout;

        public SymbolPlanExecutor(SymbolCatalog catalog = null, LayoutEngine layout = null)
        {
            _catalog = catalog ?? SymbolCatalog.Default();
            _layout = layout ?? new LayoutEngine();
        }

        public SymbolExecutionReport Execute(ProjectPlan plan, ISymbolHost host, bool dryRun = false)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            return Execute(plan, _layout.Place(plan), host, dryRun);
        }

        public SymbolExecutionReport Execute(ProjectPlan plan, IList<Placement> placements,
            ISymbolHost host, bool dryRun = false)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (placements == null) throw new ArgumentNullException("placements");
            if (!dryRun && host == null) throw new ArgumentNullException("host");

            // Preflight, before the host is touched at all: every kind must
            // resolve to a symbol and every planned connection must have
            // placed endpoints. No catalog entry, no write — never a guess,
            // never a half-generated page.
            var operations = ResolveOperations(plan, placements);
            var connections = VerifyConnections(plan, placements);
            if (connections.HasErrors)
                throw new InvalidOperationException(
                    "Planned connections do not match the placements: " +
                    FirstError(connections));

            var report = new SymbolExecutionReport(dryRun);
            report.Connections = connections;
            foreach (var reference in _layout.CrossReferences(placements))
                report.CrossReferences.Add(reference);
            foreach (var jump in connections.InterruptionPoints)
                report.Actions.Add(jump.ToString());

            // Idempotence snapshot, taken before writing: creating
            // "=MOTOR1-Q1" must not make "=MOTOR1" look pre-existing and
            // skip the rest of its own structure in the same run.
            var existingTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var existingStructures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!dryRun)
            {
                foreach (var op in operations)
                {
                    if (host.TagExists(op.Tag)) existingTags.Add(op.Tag);
                    if (op.Structure != null && host.StructureExists(op.Structure))
                        existingStructures.Add(op.Structure);
                }
            }

            foreach (var page in plan.Pages)
            {
                if (!dryRun) host.EnsurePage(page.Name, page.Role);
                var createdHere = false;
                foreach (var op in operations)
                {
                    if (!string.Equals(op.PageName, page.Name, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (existingTags.Contains(op.Tag))
                    {
                        report.Skipped.Add(op + " — tag already exists, not duplicated");
                        continue;
                    }
                    if (op.Structure != null && existingStructures.Contains(op.Structure))
                    {
                        report.Skipped.Add(op + " — structure " + op.Structure +
                                           " already exists, not duplicated");
                        continue;
                    }
                    report.Operations.Add(op);
                    report.Actions.Add(op.ToString());
                    if (!dryRun) host.CreateFunction(op);
                    createdHere = true;
                }
                if (createdHere)
                {
                    report.Actions.Add("RegenerateConnections on page " + page.Name);
                    if (!dryRun) host.RegenerateConnections(page.Name);
                }
            }

            if (report.CrossReferences.Count > 0)
            {
                report.Actions.Add("ApplyCrossReferences (" +
                                   report.CrossReferences.Count + " devices)");
                if (!dryRun) host.ApplyCrossReferences(report.CrossReferences);
            }
            return report;
        }

        /// <summary>
        /// Check planned connections against placement alignment, without a
        /// host. Also marks potentials that jump columns/pages for
        /// interruption points (driven by LayoutEngine.PotentialColumns).
        /// </summary>
        public SymbolConnectionReport VerifyConnections(ProjectPlan plan, IList<Placement> placements)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (placements == null) throw new ArgumentNullException("placements");
            var report = new SymbolConnectionReport();
            var byPageAndTag = new Dictionary<string, Placement>(StringComparer.OrdinalIgnoreCase);
            var byTag = new Dictionary<string, Placement>(StringComparer.OrdinalIgnoreCase);
            foreach (var placement in placements)
            {
                byPageAndTag[placement.PageName + "|" + placement.Tag] = placement;
                if (!byTag.ContainsKey(placement.Tag)) byTag[placement.Tag] = placement;
            }

            var potentialPages = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in plan.Pages)
                foreach (var conn in page.Connections)
                {
                    report.PlannedCount++;
                    var source = ResolveEndpoint(conn.Source, page.Name, byPageAndTag, byTag);
                    var target = ResolveEndpoint(conn.Target, page.Name, byPageAndTag, byTag);
                    if (source == null || target == null)
                    {
                        report.Issues.Add(new PlanIssue(IssueSeverity.Error, "OLM041",
                            "Connection " + conn.Source + " -> " + conn.Target +
                            " on page " + page.Name + " has an endpoint with no placement (" +
                            (source == null ? conn.Source : conn.Target) + ")."));
                        continue;
                    }

                    var samePage = string.Equals(source.PageName, target.PageName,
                        StringComparison.OrdinalIgnoreCase);
                    var axisDelta = Math.Abs(source.ConnectionX - target.ConnectionX);
                    if (samePage && axisDelta <= AxisEpsilonMm)
                    {
                        report.AlignedCount++;
                    }
                    else if (samePage && source.Column == target.Column)
                    {
                        report.Issues.Add(new PlanIssue(IssueSeverity.Warning, "OLM042",
                            "Connection " + conn.Source + " -> " + conn.Target +
                            " shares column " + (source.Column + 1) + " on page " +
                            page.Name + " but not the connection axis (X " +
                            source.ConnectionX + " vs " + target.ConnectionX +
                            "); autoconnect will not provoke it as placed."));
                    }
                    else
                    {
                        report.CrossColumnConnections.Add(
                            conn.Source + " -> " + conn.Target +
                            (conn.Potential != null ? " (" + conn.Potential + ")" : "") +
                            ": " + source.PageName + "/" + (source.Column + 1) +
                            " -> " + target.PageName + "/" + (target.Column + 1));
                    }

                    if (conn.Potential != null)
                    {
                        List<string> pages;
                        if (!potentialPages.TryGetValue(conn.Potential, out pages))
                            potentialPages[conn.Potential] = pages = new List<string>();
                        foreach (var endpoint in new[] { source, target })
                            if (!pages.Contains(endpoint.PageName)) pages.Add(endpoint.PageName);
                    }
                }

            foreach (var pair in _layout.PotentialColumns(plan, placements))
            {
                List<string> pages;
                if (!potentialPages.TryGetValue(pair.Key, out pages))
                    pages = new List<string>();
                if (pair.Value.Count > 1 || pages.Count > 1)
                {
                    var xs = new List<double>(pair.Value);
                    xs.Sort();
                    report.InterruptionPoints.Add(new PotentialJump(pair.Key, xs, pages));
                }
            }
            return report;
        }

        // Devices to placements to catalog symbols. A tag shared across
        // pages with the same kind is one device (as in Check()); it is
        // created once, at its first placement.
        private IList<SymbolOperation> ResolveOperations(ProjectPlan plan, IList<Placement> placements)
        {
            var placementByPageAndTag = new Dictionary<string, Placement>(StringComparer.OrdinalIgnoreCase);
            foreach (var placement in placements)
                placementByPageAndTag[placement.PageName + "|" + placement.Tag] = placement;

            var operations = new List<SymbolOperation>();
            var seenTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var missing = new List<string>();
            foreach (var page in plan.Pages)
                foreach (var device in page.Devices)
                {
                    if (!seenTags.Add(device.Tag)) continue;
                    Placement placement;
                    if (!placementByPageAndTag.TryGetValue(page.Name + "|" + device.Tag, out placement))
                        throw new InvalidOperationException(
                            "Device " + device.Tag + " on page " + page.Name +
                            " has no placement; run LayoutEngine.Place on this plan first.");
                    SymbolCatalogEntry symbol;
                    if (!_catalog.TryGet(device.Kind, out symbol))
                    {
                        missing.Add(device.Tag + " (" + device.Kind + ")");
                        continue;
                    }
                    operations.Add(new SymbolOperation(page.Name, device.Tag, device.Kind,
                        symbol, placement.X, placement.Y, placement.ConnectionX,
                        placement.Column, StructureOf(device.Tag), device.PartNumber,
                        device.Properties));
                }
            if (missing.Count > 0)
                throw new InvalidOperationException(
                    "No catalog symbol for " + string.Join(", ", missing) +
                    ". Add the kind to the SymbolCatalog; Olmeca does not guess symbols.");
            return operations;
        }

        // Endpoint "-KM1:2" resolves to device "-KM1"; an endpoint that is
        // itself a device tag ("-A2:I0.0", "-X1:1") resolves exactly first.
        private static Placement ResolveEndpoint(string endpoint, string pageName,
            Dictionary<string, Placement> byPageAndTag, Dictionary<string, Placement> byTag)
        {
            var candidate = endpoint;
            while (!string.IsNullOrEmpty(candidate))
            {
                Placement placement;
                if (byPageAndTag.TryGetValue(pageName + "|" + candidate, out placement))
                    return placement;
                if (byTag.TryGetValue(candidate, out placement))
                    return placement;
                var cut = candidate.LastIndexOf(':');
                if (cut < 0) break;
                candidate = candidate.Substring(0, cut);
            }
            return null;
        }

        private static string StructureOf(string tag)
        {
            if (string.IsNullOrEmpty(tag) || (tag[0] != '=' && tag[0] != '+')) return null;
            var dash = tag.IndexOf('-');
            return dash > 1 ? tag.Substring(0, dash) : null;
        }

        private static string FirstError(SymbolConnectionReport report)
        {
            foreach (var issue in report.Issues)
                if (issue.Severity == IssueSeverity.Error) return issue.ToString();
            return "unknown";
        }
    }

    /// <summary>In-memory host for tests and dry_run without EPLAN. Creating
    /// the same tag twice throws, so a broken idempotence check fails here
    /// instead of silently duplicating in a real project.</summary>
    public sealed class InMemorySymbolHost : ISymbolHost
    {
        public InMemorySymbolHost()
        {
            Pages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Structures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Functions = new List<SymbolOperation>();
            RegeneratedPages = new List<string>();
            CrossReferencesApplied = new List<CrossReference>();
        }

        public HashSet<string> Pages { get; private set; }
        public HashSet<string> Structures { get; private set; }
        public HashSet<string> Tags { get; private set; }
        public IList<SymbolOperation> Functions { get; private set; }
        public IList<string> RegeneratedPages { get; private set; }
        public IList<CrossReference> CrossReferencesApplied { get; private set; }

        public bool PageExists(string pageName) { return Pages.Contains(pageName); }

        public void EnsurePage(string pageName, PageRole role) { Pages.Add(pageName); }

        public bool StructureExists(string structure) { return Structures.Contains(structure); }

        public bool TagExists(string tag) { return Tags.Contains(tag); }

        public void CreateFunction(SymbolOperation operation)
        {
            if (!Tags.Add(operation.Tag))
                throw new InvalidOperationException(
                    "Duplicate function creation for tag " + operation.Tag + ".");
            if (operation.Structure != null) Structures.Add(operation.Structure);
            Functions.Add(operation);
        }

        public void RegenerateConnections(string pageName)
        {
            RegeneratedPages.Add(pageName);
        }

        public void ApplyCrossReferences(IList<CrossReference> references)
        {
            foreach (var reference in references) CrossReferencesApplied.Add(reference);
        }
    }
}
