using System;
using System.Collections.Generic;
using System.Globalization;

namespace Olmeca
{
    /// <summary>
    /// An Olmeca project. The AI writes a short program against this API;
    /// the framework compiles it into a <see cref="ProjectPlan"/> that can be validated
    /// with <see cref="Check"/> before any backend touches EPLAN.
    /// </summary>
    public sealed class Project
    {
        private readonly List<Page> _pages = new List<Page>();

        public Project(string name, int voltage = 400, int controlVoltage = 24)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("name");
            Name = name;
            Voltage = voltage;
            ControlVoltage = controlVoltage;
        }

        public string Name { get; private set; }
        public int Voltage { get; private set; }
        public int ControlVoltage { get; private set; }
        public IReadOnlyList<Page> Pages { get { return _pages; } }

        public Page Page(string name, PageRole role = PageRole.Schematic)
        {
            var page = new Page(this, name, role);
            _pages.Add(page);
            return page;
        }

        /// <summary>Compiles the program into an operation plan.</summary>
        public ProjectPlan BuildPlan()
        {
            var plan = new ProjectPlan(Name, Voltage, ControlVoltage);
            foreach (var page in _pages) plan.Pages.Add(page.Plan);
            return plan;
        }

        /// <summary>
        /// Validation without EPLAN: parameters, duplicates and basic
        /// electrical rules. An error found here must never reach EPLAN.
        /// </summary>
        public IReadOnlyList<PlanIssue> Check()
        {
            var issues = new List<PlanIssue>();
            var plan = BuildPlan();

            if (Voltage != 230 && Voltage != 400)
                issues.Add(Err("OLM001", "Unsupported power voltage: " + Voltage + " V (230 or 400)."));
            if (ControlVoltage != 24 && ControlVoltage != 230)
                issues.Add(Err("OLM002", "Unsupported control voltage: " + ControlVoltage + " V (24 or 230)."));

            var pageNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var tagKinds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in plan.Pages)
            {
                if (!pageNames.Add(page.Name))
                    issues.Add(Err("OLM003", "Duplicate page: " + page.Name));
                var pageTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var device in page.Devices)
                {
                    if (!pageTags.Add(device.Tag))
                        issues.Add(Err("OLM004", "Duplicate tag on page " + page.Name + ": " + device.Tag));
                    // The same tag with the same kind on several pages is one
                    // shared device (e.g. the -XPLC strip referenced from the
                    // PLC page and the door page), as in EPLAN itself. The
                    // same tag claiming two kinds is a real duplicate.
                    string kind;
                    if (tagKinds.TryGetValue(device.Tag, out kind))
                    {
                        if (!string.Equals(kind, device.Kind, StringComparison.OrdinalIgnoreCase))
                            issues.Add(Err("OLM004", "Duplicate tag: " + device.Tag +
                                " (" + kind + " vs " + device.Kind + ")"));
                    }
                    else
                    {
                        tagKinds[device.Tag] = device.Kind;
                        tags.Add(device.Tag);
                    }
                    CheckDevice(device, issues);
                }
            }

            foreach (var page in plan.Pages)
                foreach (var conn in page.Connections)
                {
                    CheckEndpoint(conn.Source, tags, issues);
                    CheckEndpoint(conn.Target, tags, issues);
                    if (string.IsNullOrEmpty(conn.Potential))
                        issues.Add(Warn("OLM005", "Connection without potential: " + conn.Source + " -> " + conn.Target));
                }

            CheckElectrical(plan, issues);
            CheckAddresses(plan, issues);
            return issues;
        }

        /// <summary>Throws if Check() finds errors.</summary>
        public ProjectPlan EnsureValid()
        {
            var issues = Check();
            foreach (var issue in issues)
                if (issue.Severity == IssueSeverity.Error)
                    throw new InvalidOperationException("Invalid plan: " + issue);
            return BuildPlan();
        }

        private static void CheckDevice(DevicePlan device, List<PlanIssue> issues)
        {
            double kw, amps;
            if (TryGet(device, "kw", out kw) && kw <= 0)
                issues.Add(Err("OLM010", device.Tag + ": power must be > 0 kW."));
            if (TryGet(device, "amps", out amps) && amps <= 0)
                issues.Add(Err("OLM011", device.Tag + ": current must be > 0 A."));
        }

        private static void CheckEndpoint(string endpoint, HashSet<string> tags, List<PlanIssue> issues)
        {
            var tag = endpoint.Split(':')[0];
            if (!tags.Contains(tag))
                issues.Add(Err("OLM006", "Connection to missing device: " + endpoint));
        }

        // Basic electrical rules (extended in Sprint 3).
        private static void CheckElectrical(ProjectPlan plan, List<PlanIssue> issues)
        {
            foreach (var page in plan.Pages)
                foreach (var device in page.Devices)
                {
                    double setting, rated;
                    // The protection setting must track the motor rated current.
                    if (TryGet(device, "setting_a", out setting) &&
                        TryGet(device, "rated_a", out rated) && rated > 0)
                    {
                        var ratio = setting / rated;
                        if (ratio < 0.8 || ratio > 1.25)
                            issues.Add(Err("OLM020", device.Tag + ": protection setting " +
                                Fmt(setting) + " A inconsistent with rated current " + Fmt(rated) + " A."));
                    }
                    double cable, amps;
                    if (TryGet(device, "cable_mm2", out cable) &&
                        TryGet(device, "amps", out amps) && amps > 0)
                    {
                        var min = MinCableMm2(amps);
                        if (cable < min)
                            issues.Add(Err("OLM021", device.Tag + ": cable " + Fmt(cable) +
                                " mm2 is undersized for " + Fmt(amps) + " A (guideline minimum " + Fmt(min) + " mm2)."));
                    }
                }
        }

        // PLC addresses and terminals: a duplicate is always an error.
        private static void CheckAddresses(ProjectPlan plan, List<PlanIssue> issues)
        {
            var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var terminals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in plan.Pages)
                foreach (var device in page.Devices)
                {
                    string value;
                    if (device.Properties.TryGetValue("plc_address", out value))
                    {
                        if (!addresses.Add(value))
                            issues.Add(Err("OLM030", "Duplicate PLC address: " + value));
                        if (value.Length < 2 || "IQ".IndexOf(value[0]) < 0)
                            issues.Add(Warn("OLM031", "Suspicious PLC address: " + value));
                    }
                    if (device.Properties.TryGetValue("terminal", out value) &&
                        !terminals.Add(value))
                        issues.Add(Err("OLM032", "Duplicate terminal: " + value));
                }
        }

        /// <summary>Guideline minimum cross-section (Cu, PVC, approx. method B2).</summary>
        public static double MinCableMm2(double amps)
        {
            if (amps <= 13) return 1.5;
            if (amps <= 18) return 2.5;
            if (amps <= 25) return 4;
            if (amps <= 32) return 6;
            if (amps <= 45) return 10;
            if (amps <= 60) return 16;
            if (amps <= 80) return 25;
            if (amps <= 100) return 35;
            return 50;
        }

        internal static bool TryGet(DevicePlan device, string key, out double value)
        {
            value = 0;
            string text;
            return device.Properties.TryGetValue(key, out text) &&
                   double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        internal static string Fmt(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static PlanIssue Err(string code, string message)
        {
            return new PlanIssue(IssueSeverity.Error, code, message);
        }

        private static PlanIssue Warn(string code, string message)
        {
            return new PlanIssue(IssueSeverity.Warning, code, message);
        }
    }
}
