using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Olmeca
{
    /// <summary>
    /// One parts-catalog entry: a device kind plus optional kW / amps
    /// ranges maps to a part number (article) in the user's own parts
    /// database. A null bound is unbounded on that side; an entry with
    /// no bounds at all matches every device of the kind; an entry whose
    /// min equals its max is an exact-value match. Bounds are inclusive.
    /// </summary>
    public sealed class PartsCatalogEntry
    {
        public PartsCatalogEntry(string kind, string partNumber,
            double? minKw = null, double? maxKw = null,
            double? minAmps = null, double? maxAmps = null)
        {
            if (string.IsNullOrEmpty(kind)) throw new ArgumentException("kind");
            if (string.IsNullOrEmpty(partNumber)) throw new ArgumentException("partNumber");
            CheckRange("kW", minKw, maxKw);
            CheckRange("amps", minAmps, maxAmps);
            Kind = kind.Trim();
            PartNumber = partNumber.Trim();
            MinKw = minKw;
            MaxKw = maxKw;
            MinAmps = minAmps;
            MaxAmps = maxAmps;
        }

        public string Kind { get; private set; }
        public string PartNumber { get; private set; }
        public double? MinKw { get; private set; }
        public double? MaxKw { get; private set; }
        public double? MinAmps { get; private set; }
        public double? MaxAmps { get; private set; }

        /// <summary>True when the entry constrains kW and/or amps.</summary>
        public bool IsConstrained
        {
            get { return MinKw.HasValue || MaxKw.HasValue || MinAmps.HasValue || MaxAmps.HasValue; }
        }

        /// <summary>
        /// True when every constrained dimension is a single exact value
        /// (min == max). An unconstrained entry is not exact: it is the
        /// fallback for its kind.
        /// </summary>
        public bool IsExact
        {
            get
            {
                return IsConstrained &&
                    (!MinKw.HasValue && !MaxKw.HasValue || MinKw.HasValue && MinKw == MaxKw) &&
                    (!MinAmps.HasValue && !MaxAmps.HasValue || MinAmps.HasValue && MinAmps == MaxAmps);
            }
        }

        public bool Matches(string kind, double? kw, double? amps)
        {
            if (!string.Equals(Kind, kind, StringComparison.OrdinalIgnoreCase)) return false;
            return InRange(kw, MinKw, MaxKw) && InRange(amps, MinAmps, MaxAmps);
        }

        private static bool InRange(double? value, double? min, double? max)
        {
            if (!min.HasValue && !max.HasValue) return true;
            // A constrained dimension needs the device to carry the
            // parameter; without it the entry cannot claim the device.
            if (!value.HasValue) return false;
            if (min.HasValue && value.Value < min.Value) return false;
            if (max.HasValue && value.Value > max.Value) return false;
            return true;
        }

        private static void CheckRange(string name, double? min, double? max)
        {
            if (min.HasValue && min.Value < 0)
                throw new ArgumentException(name + " range minimum must not be negative.");
            if (max.HasValue && max.Value < 0)
                throw new ArgumentException(name + " range maximum must not be negative.");
            if (min.HasValue && max.HasValue && min.Value > max.Value)
                throw new ArgumentException(name + " range minimum exceeds its maximum.");
        }

        internal int ConstrainedDimensions
        {
            get
            {
                var n = 0;
                if (MinKw.HasValue || MaxKw.HasValue) n++;
                if (MinAmps.HasValue || MaxAmps.HasValue) n++;
                return n;
            }
        }

        internal int ExactDimensions
        {
            get
            {
                var n = 0;
                if (MinKw.HasValue && MinKw == MaxKw) n++;
                if (MinAmps.HasValue && MinAmps == MaxAmps) n++;
                return n;
            }
        }

        // Narrower is more specific. A one-sided bound counts as very
        // wide, so a closed range always beats a one-sided one.
        internal double TotalWidth
        {
            get { return Width(MinKw, MaxKw) + Width(MinAmps, MaxAmps); }
        }

        private static double Width(double? min, double? max)
        {
            if (!min.HasValue && !max.HasValue) return 0;
            if (!min.HasValue || !max.HasValue) return 1e9;
            return max.Value - min.Value;
        }

        // Smallest adequate frame: at a shared boundary (7.5 kW in both
        // 4-7.5 and 7.5-11) the entry with the smaller maximum wins.
        internal double MaxSum
        {
            get
            {
                var sum = 0.0;
                if (MaxKw.HasValue) sum += MaxKw.Value;
                if (MaxAmps.HasValue) sum += MaxAmps.Value;
                return sum;
            }
        }

        public override string ToString()
        {
            return Kind + " -> " + PartNumber;
        }
    }

    /// <summary>A device the catalog could not resolve to an article.</summary>
    public sealed class UnresolvedPart
    {
        public UnresolvedPart(string tag, string kind, double? kw, double? amps)
        {
            Tag = tag;
            Kind = kind;
            Kw = kw;
            Amps = amps;
        }

        public string Tag { get; private set; }
        public string Kind { get; private set; }
        public double? Kw { get; private set; }
        public double? Amps { get; private set; }

        public override string ToString()
        {
            var text = Tag + " (" + Kind;
            if (Kw.HasValue) text += ", " + PartsCatalog.Fmt(Kw.Value) + " kW";
            if (Amps.HasValue) text += ", " + PartsCatalog.Fmt(Amps.Value) + " A";
            return text + ")";
        }
    }

    /// <summary>Result of applying a catalog to a plan.</summary>
    public sealed class PartsApplyReport
    {
        internal PartsApplyReport()
        {
            Assignments = new List<string>();
            Unresolved = new List<UnresolvedPart>();
        }

        /// <summary>Device instances whose empty PartNumber was filled.</summary>
        public int AssignedCount { get; internal set; }

        /// <summary>Devices that already carried a part number (never overwritten).</summary>
        public int AlreadySetCount { get; internal set; }

        /// <summary>"tag (kind) -> part number" per assignment, for dry_run.</summary>
        public IList<string> Assignments { get; private set; }

        /// <summary>Devices with no article, one per tag (shared tags once).</summary>
        public IList<UnresolvedPart> Unresolved { get; private set; }
    }

    /// <summary>
    /// Replaceable mapping from device kind + parameters (kW, amps) to a
    /// part number in the user's parts database (Sprint 10). Olmeca ships
    /// no article database: <see cref="Default"/> is PLACEHOLDER example
    /// data only, meant to be replaced wholesale. Catalog is data, not
    /// code, like the macro catalog; no match is a warning (OLM050),
    /// never a guessed article.
    ///
    /// Resolution, among the entries of the device's kind that match:
    /// more constrained dimensions first, then exact-value dimensions,
    /// then the smaller maximum (smallest adequate frame at a
    /// shared boundary), then the narrower range, then the entry added last.
    /// That last rule is the override mechanism: adding an entry equal
    /// in specificity to an existing one replaces it.
    /// </summary>
    public sealed class PartsCatalog
    {
        private readonly List<PartsCatalogEntry> _entries = new List<PartsCatalogEntry>();
        private readonly HashSet<string> _exempt =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public PartsCatalog()
        {
            // Logical / field kinds that are not purchasable articles by
            // default: a PLC channel is not a device, and the motor is
            // usually the customer's. Apply still fills them if an entry
            // matches; they only stay out of the unresolved report and
            // OLM050. Require(kind) turns the warning back on.
            _exempt.Add("motor");
            _exempt.Add("plc_channel");
            _exempt.Add("plc_di");
            _exempt.Add("plc_do");
        }

        public IReadOnlyList<PartsCatalogEntry> Entries { get { return _entries.ToArray(); } }

        public PartsCatalog Add(PartsCatalogEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            _entries.Add(entry);
            return this;
        }

        public PartsCatalog Add(string kind, string partNumber,
            double? minKw = null, double? maxKw = null,
            double? minAmps = null, double? maxAmps = null)
        {
            return Add(new PartsCatalogEntry(kind, partNumber, minKw, maxKw, minAmps, maxAmps));
        }

        /// <summary>Exact-value entry: matches only this kW and/or amps.</summary>
        public PartsCatalog AddExact(string kind, string partNumber,
            double? kw = null, double? amps = null)
        {
            return Add(new PartsCatalogEntry(kind, partNumber, kw, kw, amps, amps));
        }

        /// <summary>Kind needs no article: no OLM050, not unresolved.</summary>
        public PartsCatalog Exempt(string kind)
        {
            if (string.IsNullOrEmpty(kind)) throw new ArgumentException("kind");
            _exempt.Add(kind.Trim());
            return this;
        }

        /// <summary>Undo an exemption (including the built-in ones).</summary>
        public PartsCatalog Require(string kind)
        {
            if (string.IsNullOrEmpty(kind)) throw new ArgumentException("kind");
            _exempt.Remove(kind.Trim());
            return this;
        }

        public bool IsExempt(string kind)
        {
            return kind != null && _exempt.Contains(kind);
        }

        /// <summary>
        /// Resolves one device. kW comes from its "kw" property; amps
        /// from "amps", falling back to "rated_a" then "setting_a"
        /// (motor breakers and thermal relays carry those instead).
        /// </summary>
        public bool TryResolve(DevicePlan device, out string partNumber)
        {
            if (device == null) throw new ArgumentNullException("device");
            double? kw, amps;
            Parameters(device, out kw, out amps);
            return TryResolve(device.Kind, kw, amps, out partNumber);
        }

        public bool TryResolve(string kind, double? kw, double? amps, out string partNumber)
        {
            partNumber = null;
            PartsCatalogEntry best = null;
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (!entry.Matches(kind, kw, amps)) continue;
                // ">=" on the final tie keeps the last-added entry, which
                // is what makes Add an override.
                if (best == null || Compare(entry, best) >= 0) best = entry;
            }
            if (best == null) return false;
            partNumber = best.PartNumber;
            return true;
        }

        // Positive when a is more specific than b, 0 when equally so.
        private static int Compare(PartsCatalogEntry a, PartsCatalogEntry b)
        {
            var c = a.ConstrainedDimensions.CompareTo(b.ConstrainedDimensions);
            if (c != 0) return c;
            c = a.ExactDimensions.CompareTo(b.ExactDimensions);
            if (c != 0) return c;
            c = b.MaxSum.CompareTo(a.MaxSum);          // smaller frame wins
            if (c != 0) return c;
            return b.TotalWidth.CompareTo(a.TotalWidth); // then narrower
        }

        /// <summary>
        /// Fills DevicePlan.PartNumber wherever it is empty and the
        /// catalog resolves the device. A part number set by hand (via
        /// Page.Device) is never overwritten. Mutates the plan's
        /// devices, which are the same objects the Project holds, so a
        /// later BuildPlan() shows the articles. Exempt kinds are filled
        /// when an entry matches but never reported unresolved.
        /// </summary>
        public PartsApplyReport Apply(ProjectPlan plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            var report = new PartsApplyReport();
            var unresolvedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in plan.Pages)
                foreach (var device in page.Devices)
                {
                    if (!string.IsNullOrEmpty(device.PartNumber))
                    {
                        report.AlreadySetCount++;
                        continue;
                    }
                    string partNumber;
                    if (TryResolve(device, out partNumber))
                    {
                        device.PartNumber = partNumber;
                        report.AssignedCount++;
                        report.Assignments.Add(device.Tag + " (" + device.Kind + ") -> " + partNumber);
                    }
                    else if (!IsExempt(device.Kind) && unresolvedTags.Add(device.Tag))
                    {
                        double? kw, amps;
                        Parameters(device, out kw, out amps);
                        report.Unresolved.Add(new UnresolvedPart(device.Tag, device.Kind, kw, amps));
                    }
                }
            return report;
        }

        /// <summary>
        /// OLM050 (warning) for every device with no article that this
        /// catalog cannot resolve either, one per tag. Pure: it does not
        /// mutate the plan, and a resolvable device does not warn even
        /// before Apply runs. Combine with Project.Check() issues for
        /// the full pre-write report; this does not replace it.
        /// </summary>
        public IReadOnlyList<PlanIssue> Check(ProjectPlan plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            var issues = new List<PlanIssue>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in plan.Pages)
                foreach (var device in page.Devices)
                {
                    if (!seen.Add(device.Tag)) continue;
                    if (!string.IsNullOrEmpty(device.PartNumber)) continue;
                    if (IsExempt(device.Kind)) continue;
                    string partNumber;
                    if (TryResolve(device, out partNumber)) continue;
                    double? kw, amps;
                    Parameters(device, out kw, out amps);
                    issues.Add(new PlanIssue(IssueSeverity.Warning, "OLM050",
                        new UnresolvedPart(device.Tag, device.Kind, kw, amps) +
                        ": no article in parts catalog."));
                }
            return issues;
        }

        internal static void Parameters(DevicePlan device, out double? kw, out double? amps)
        {
            kw = Get(device, "kw");
            amps = Get(device, "amps") ?? Get(device, "rated_a") ?? Get(device, "setting_a");
        }

        private static double? Get(DevicePlan device, string key)
        {
            string text;
            double value;
            if (device.Properties.TryGetValue(key, out text) &&
                double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return value;
            return null;
        }

        internal static string Fmt(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        // ---- Text file format (docs/PARTS-CATALOG.md) ----
        // One entry per line, pipe-delimited, no dependencies:
        //   kind | part_number | min_kw | max_kw | min_amps | max_amps
        // Empty bound = unbounded. '#' starts a comment line. An
        // "exempt | kind" line exempts a kind; a header line starting
        // with "kind | part_number" is skipped. Numbers accept '.' or
        // ',' as the decimal separator. Part numbers must not contain
        // '|' or a newline.

        public static PartsCatalog Parse(string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            using (var reader = new StringReader(text))
                return Load(reader);
        }

        public static PartsCatalog Load(TextReader reader)
        {
            if (reader == null) throw new ArgumentNullException("reader");
            var catalog = new PartsCatalog();
            string line;
            var number = 0;
            while ((line = reader.ReadLine()) != null)
            {
                number++;
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#")) continue;
                var fields = trimmed.Split('|');
                for (var i = 0; i < fields.Length; i++) fields[i] = fields[i].Trim();

                if (string.Equals(fields[0], "exempt", StringComparison.OrdinalIgnoreCase))
                {
                    if (fields.Length != 2 || fields[1].Length == 0)
                        throw BadLine(number, "expected 'exempt | kind'.");
                    catalog.Exempt(fields[1]);
                    continue;
                }
                if (string.Equals(fields[0], "kind", StringComparison.OrdinalIgnoreCase) &&
                    fields.Length > 1 &&
                    string.Equals(fields[1], "part_number", StringComparison.OrdinalIgnoreCase))
                    continue; // header
                if (fields.Length < 2 || fields.Length > 6)
                    throw BadLine(number,
                        "expected 'kind | part_number | min_kw | max_kw | min_amps | max_amps'.");
                try
                {
                    catalog.Add(fields[0], fields[1],
                        Bound(fields, 2, number), Bound(fields, 3, number),
                        Bound(fields, 4, number), Bound(fields, 5, number));
                }
                catch (ArgumentException ex)
                {
                    throw BadLine(number, ex.Message);
                }
            }
            return catalog;
        }

        public static PartsCatalog LoadFile(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("path");
            using (var reader = new StreamReader(path))
                return Load(reader);
        }

        private static double? Bound(string[] fields, int index, int lineNumber)
        {
            if (index >= fields.Length || fields[index].Length == 0) return null;
            var text = fields[index];
            if (text.IndexOf('.') < 0) text = text.Replace(',', '.');
            double value;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                throw BadLine(lineNumber, "not a number: '" + fields[index] + "'.");
            return value;
        }

        private static FormatException BadLine(int number, string message)
        {
            return new FormatException("Parts catalog line " + number + ": " + message);
        }

        /// <summary>Serialises back to the text format (round-trips via Parse).</summary>
        public string ToText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Olmeca parts catalog: kind | part_number | min_kw | max_kw | min_amps | max_amps");
            foreach (var kind in _exempt) sb.AppendLine("exempt | " + kind);
            foreach (var entry in _entries)
            {
                sb.Append(entry.Kind).Append(" | ").Append(entry.PartNumber)
                  .Append(" | ").Append(BoundText(entry.MinKw))
                  .Append(" | ").Append(BoundText(entry.MaxKw))
                  .Append(" | ").Append(BoundText(entry.MinAmps))
                  .Append(" | ").Append(BoundText(entry.MaxAmps))
                  .AppendLine();
            }
            return sb.ToString();
        }

        private static string BoundText(double? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "";
        }

        /// <summary>
        /// PLACEHOLDER example data covering the SmartPanel device kinds.
        /// These are not manufacturer references and not verified against
        /// any parts database; replace the whole catalog (or override
        /// entries) with articles from the user's own database before
        /// generating anything real. The smallest frame of each ranged
        /// kind leaves its lower bound empty so nothing falls below it.
        /// </summary>
        public static PartsCatalog Default()
        {
            var c = new PartsCatalog();
            // Distribution
            c.Add("main_breaker", "PLACEHOLDER-MAIN-BREAKER-63A", maxAmps: 63);
            c.Add("main_breaker", "PLACEHOLDER-MAIN-BREAKER-160A", minAmps: 63, maxAmps: 160);
            c.Add("main_breaker", "PLACEHOLDER-MAIN-BREAKER-250A", minAmps: 160, maxAmps: 250);
            c.Add("line_breaker", "PLACEHOLDER-LINE-BREAKER-16A", maxAmps: 16);
            c.Add("line_breaker", "PLACEHOLDER-LINE-BREAKER-32A", minAmps: 16, maxAmps: 32);
            c.Add("line_breaker", "PLACEHOLDER-LINE-BREAKER-63A", minAmps: 32, maxAmps: 63);
            c.Add("power_meter", "PLACEHOLDER-POWER-METER");
            c.Add("earth_bar", "PLACEHOLDER-EARTH-BAR");
            // Motor output protection (amps resolve via rated_a)
            foreach (var kind in new[] { "motor_breaker", "thermal_relay" })
            {
                var prefix = kind == "motor_breaker"
                    ? "PLACEHOLDER-MOTOR-BREAKER-" : "PLACEHOLDER-THERMAL-RELAY-";
                c.Add(kind, prefix + "4A", maxAmps: 4);
                c.Add(kind, prefix + "6.3A", minAmps: 4, maxAmps: 6.3);
                c.Add(kind, prefix + "10A", minAmps: 6.3, maxAmps: 10);
                c.Add(kind, prefix + "16A", minAmps: 10, maxAmps: 16);
                c.Add(kind, prefix + "25A", minAmps: 16, maxAmps: 25);
                c.Add(kind, prefix + "40A", minAmps: 25, maxAmps: 40);
            }
            c.Add("fuses", "PLACEHOLDER-FUSE-SET");
            // Contactors and drives by kW
            c.Add("contactor", "PLACEHOLDER-CONTACTOR-4KW", maxKw: 4);
            c.Add("contactor", "PLACEHOLDER-CONTACTOR-7.5KW", minKw: 4, maxKw: 7.5);
            c.Add("contactor", "PLACEHOLDER-CONTACTOR-11KW", minKw: 7.5, maxKw: 11);
            c.Add("contactor", "PLACEHOLDER-CONTACTOR-15KW", minKw: 11, maxKw: 15);
            c.Add("contactor", "PLACEHOLDER-CONTACTOR-22KW", minKw: 15, maxKw: 22);
            c.Add("contactor", "PLACEHOLDER-CONTACTOR-37KW", minKw: 22, maxKw: 37);
            c.Add("vfd", "PLACEHOLDER-VFD-4KW", maxKw: 4);
            c.Add("vfd", "PLACEHOLDER-VFD-7.5KW", minKw: 4, maxKw: 7.5);
            c.Add("vfd", "PLACEHOLDER-VFD-15KW", minKw: 7.5, maxKw: 15);
            c.Add("vfd", "PLACEHOLDER-VFD-30KW", minKw: 15, maxKw: 30);
            c.Add("timer", "PLACEHOLDER-TIMER");
            // Terminals
            c.Add("terminal_strip", "PLACEHOLDER-TERMINAL-STRIP-ACCESSORIES");
            c.Add("terminal", "PLACEHOLDER-TERMINAL-2.5MM2");
            // Door / control
            c.Add("lamp_power", "PLACEHOLDER-LAMP-WHITE");
            c.Add("lamp_running", "PLACEHOLDER-LAMP-GREEN");
            c.Add("lamp_fault", "PLACEHOLDER-LAMP-RED");
            c.Add("selector_man_0_auto", "PLACEHOLDER-SELECTOR-MAN-0-AUTO");
            c.Add("pushbutton_start", "PLACEHOLDER-PUSHBUTTON-START");
            c.Add("pushbutton_stop", "PLACEHOLDER-PUSHBUTTON-STOP");
            c.Add("emergency_stop", "PLACEHOLDER-EMERGENCY-STOP");
            // PLC cards (kind is supplied by the program; examples only)
            c.Add("plc_di16", "PLACEHOLDER-PLC-DI16");
            c.Add("plc_do16", "PLACEHOLDER-PLC-DO16");
            return c;
        }
    }
}
