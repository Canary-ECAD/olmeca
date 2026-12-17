using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Olmeca.Execution;

namespace Olmeca
{
    /// <summary>
    /// Proof that a human (or the host application's own write gate) approved
    /// executing one specific plan. The approval is bound to the plan
    /// fingerprint a dry run reported: if the program changes after approval,
    /// the fingerprint changes and <see cref="OlmecaHost.Execute"/> refuses.
    ///
    /// Only host application code may create one, via
    /// <see cref="HostGranted"/>, after its own gate has passed (in eplan-mcp:
    /// the scratch-clone rule or the confirmed saved script; in Bochica: the
    /// approval card). An agent-written program must never call
    /// <see cref="HostGranted"/> itself — that would be approving its own
    /// write. The host's script safety check is expected to deny that call in
    /// script code (see docs/INTEGRATION-ECPLAN-MCP.md); this type makes the
    /// approval explicit and auditable, it is not by itself a security
    /// boundary against code already running in the process.
    /// </summary>
    public sealed class WriteApproval
    {
        private WriteApproval(string approvedBy, string reason, string planFingerprint)
        {
            ApprovedBy = approvedBy;
            Reason = reason;
            PlanFingerprint = planFingerprint;
            GrantedUtc = DateTime.UtcNow;
        }

        /// <summary>Who or what granted it, e.g. "eplan-mcp write gate (scratch clone)".</summary>
        public string ApprovedBy { get; private set; }

        /// <summary>Why, in plain words, for the audit log.</summary>
        public string Reason { get; private set; }

        /// <summary>Fingerprint of the exact plan that was approved (from the dry run).</summary>
        public string PlanFingerprint { get; private set; }

        public DateTime GrantedUtc { get; private set; }

        /// <summary>
        /// Host application only: mint an approval for the plan whose dry run
        /// reported <paramref name="planFingerprint"/>. Agent programs receive
        /// an approval from their host; they do not create one.
        /// </summary>
        public static WriteApproval HostGranted(string approvedBy, string reason, string planFingerprint)
        {
            if (string.IsNullOrEmpty(approvedBy))
                throw new ArgumentException("approvedBy must name who approved the write.", "approvedBy");
            if (string.IsNullOrEmpty(planFingerprint))
                throw new ArgumentException(
                    "planFingerprint must be the fingerprint from the approved dry run.", "planFingerprint");
            return new WriteApproval(approvedBy, reason ?? "", planFingerprint);
        }
    }

    /// <summary>
    /// The agent-readable result of a dry run or an execution: counts, every
    /// Check() issue, the executor's action list and the plan fingerprint.
    /// <see cref="ToText"/> is for a human approving the write;
    /// <see cref="ToDictionary"/> is plain data a host can serialize to JSON.
    /// </summary>
    public sealed class HostReport
    {
        internal HostReport()
        {
            Issues = new List<PlanIssue>();
            Actions = new List<string>();
            Skipped = new List<string>();
        }

        public string ProjectName { get; internal set; }
        public int PageCount { get; internal set; }
        public int DeviceCount { get; internal set; }
        public int ConnectionCount { get; internal set; }
        public int OperationCount { get; internal set; }

        /// <summary>Check() issues, plus host-level errors (OLM9xx) if the plan cannot execute.</summary>
        public IList<PlanIssue> Issues { get; private set; }

        /// <summary>What the executor did, or in a dry run would do, one line per operation.</summary>
        public IList<string> Actions { get; private set; }

        /// <summary>Operations skipped because their structure already exists (execution only).</summary>
        public IList<string> Skipped { get; private set; }

        /// <summary>Stable hash of the plan. Approval is bound to this value.</summary>
        public string PlanFingerprint { get; internal set; }

        /// <summary>True only when this report comes from a real execution.</summary>
        public bool Executed { get; internal set; }

        /// <summary>Who approved the execution; null in a dry run.</summary>
        public string ApprovedBy { get; internal set; }

        public int ErrorCount
        {
            get
            {
                var n = 0;
                foreach (var issue in Issues)
                    if (issue.Severity == IssueSeverity.Error) n++;
                return n;
            }
        }

        public int WarningCount
        {
            get
            {
                var n = 0;
                foreach (var issue in Issues)
                    if (issue.Severity == IssueSeverity.Warning) n++;
                return n;
            }
        }

        /// <summary>True when nothing blocks execution: no error-severity issue.</summary>
        public bool CanExecute { get { return ErrorCount == 0; } }

        /// <summary>Plain-data form for hosts that answer with JSON. No Olmeca types inside.</summary>
        public Dictionary<string, object> ToDictionary()
        {
            var issues = new List<object>();
            foreach (var issue in Issues)
                issues.Add(new Dictionary<string, object>
                {
                    { "severity", issue.Severity.ToString() },
                    { "code", issue.Code },
                    { "message", issue.Message }
                });
            return new Dictionary<string, object>
            {
                { "project", ProjectName },
                { "pages", PageCount },
                { "devices", DeviceCount },
                { "connections", ConnectionCount },
                { "operations", OperationCount },
                { "errors", ErrorCount },
                { "warnings", WarningCount },
                { "can_execute", CanExecute },
                { "executed", Executed },
                { "approved_by", ApprovedBy },
                { "plan_fingerprint", PlanFingerprint },
                { "issues", issues },
                { "actions", new List<string>(Actions) },
                { "skipped", new List<string>(Skipped) }
            };
        }

        /// <summary>The report a human reads before approving (or after execution).</summary>
        public string ToText()
        {
            var sb = new StringBuilder();
            sb.Append("Olmeca ").Append(Executed ? "execution" : "dry run")
              .Append(": project \"").Append(ProjectName).Append("\" — ")
              .Append(PageCount).Append(" page(s), ")
              .Append(DeviceCount).Append(" device(s), ")
              .Append(ConnectionCount).Append(" connection(s), ")
              .Append(OperationCount).Append(" operation(s).").Append('\n');
            sb.Append("Plan fingerprint: ").Append(PlanFingerprint).Append('\n');
            if (Executed)
                sb.Append("Approved by: ").Append(ApprovedBy).Append('\n');
            else if (CanExecute)
                sb.Append("Nothing was written. Execution needs an approval bound to this fingerprint.")
                  .Append('\n');
            else
                sb.Append("Nothing was written, and this plan must not execute: fix the errors below.")
                  .Append('\n');

            if (Issues.Count == 0)
                sb.Append("Check: no issues.").Append('\n');
            else
            {
                sb.Append("Check: ").Append(ErrorCount).Append(" error(s), ")
                  .Append(WarningCount).Append(" warning(s).").Append('\n');
                foreach (var issue in Issues)
                    sb.Append("  ").Append(issue.ToString()).Append('\n');
            }

            sb.Append(Executed ? "Actions:" : "Actions that would run:").Append('\n');
            if (Actions.Count == 0) sb.Append("  (none)").Append('\n');
            foreach (var action in Actions)
                sb.Append("  ").Append(action).Append('\n');
            if (Skipped.Count > 0)
            {
                sb.Append("Skipped (already exists, not duplicated):").Append('\n');
                foreach (var skipped in Skipped)
                    sb.Append("  ").Append(skipped).Append('\n');
            }
            return sb.ToString();
        }

        public override string ToString()
        {
            return ToText();
        }
    }

    /// <summary>
    /// The entry point for script hosts (Sprint 9) and desktop hosts
    /// (Sprint 11). The discipline is the same everywhere:
    /// compile the program, <see cref="DryRun"/> it, show the report, get an
    /// approval through the host's own gate, then <see cref="Execute"/>.
    /// There is no path from a program to a write that skips the approval:
    /// without a <see cref="WriteApproval"/> bound to this exact plan,
    /// <see cref="Execute"/> refuses before touching the host.
    /// </summary>
    public static class OlmecaHost
    {
        /// <summary>
        /// Validates the program and lists what execution would do, without
        /// touching EPLAN or any host. Never throws for plan problems: errors
        /// come back as issues in the report (CanExecute false), so an agent
        /// can read them and fix its program.
        /// </summary>
        public static HostReport DryRun(Project project, MacroCatalog catalog = null)
        {
            if (project == null) throw new ArgumentNullException("project");
            var plan = project.BuildPlan();
            var report = BaseReport(project, plan);
            foreach (var issue in project.Check()) report.Issues.Add(issue);
            try
            {
                var dry = new MacroPlanExecutor(catalog).Execute(plan, null, dryRun: true);
                foreach (var action in dry.Actions) report.Actions.Add(action);
            }
            catch (InvalidOperationException e)
            {
                // e.g. a builder with no catalog macro: a plan problem the
                // agent must see, not a crash of the host.
                report.Issues.Add(new PlanIssue(IssueSeverity.Error, "OLM901", e.Message));
            }
            return report;
        }

        /// <summary>
        /// Executes the program against a real host. Refuses, before touching
        /// the host, when: there is no approval, the approval was granted for
        /// a different plan (fingerprint mismatch), or Check() finds errors.
        /// Approval never overrides a broken plan.
        /// </summary>
        public static HostReport Execute(Project project, IEplanMacroHost host,
            WriteApproval approval, MacroCatalog catalog = null)
        {
            if (project == null) throw new ArgumentNullException("project");
            if (host == null) throw new ArgumentNullException("host");
            if (approval == null)
                throw new InvalidOperationException(
                    "Refusing to write without approval. Run OlmecaHost.DryRun first, show the " +
                    "report, and let the host's write gate grant a WriteApproval for that plan.");

            var plan = project.BuildPlan();
            var fingerprint = Fingerprint(plan);
            if (!string.Equals(approval.PlanFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    "Refusing to write: the approval was granted for plan " + approval.PlanFingerprint +
                    " but this program builds plan " + fingerprint +
                    ". The program changed after approval; dry-run and approve it again.");

            var report = BaseReport(project, plan);
            foreach (var issue in project.Check()) report.Issues.Add(issue);
            if (!report.CanExecute)
            {
                PlanIssue first = null;
                foreach (var issue in report.Issues)
                    if (issue.Severity == IssueSeverity.Error) { first = issue; break; }
                throw new InvalidOperationException(
                    "Refusing to write a plan with " + report.ErrorCount +
                    " error(s). First: " + first);
            }

            var executed = new MacroPlanExecutor(catalog).Execute(plan, host, dryRun: false);
            foreach (var action in executed.Actions) report.Actions.Add(action);
            foreach (var skipped in executed.Skipped) report.Skipped.Add(skipped);
            report.Executed = true;
            report.ApprovedBy = approval.ApprovedBy;
            return report;
        }

        /// <summary>
        /// Stable fingerprint of a plan: same program, same value, on every
        /// runtime. Covers pages, devices (with parameters), connections and
        /// operations, so any change an approver would care about changes it.
        /// </summary>
        public static string Fingerprint(ProjectPlan plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            var sb = new StringBuilder();
            sb.Append("project|").Append(plan.Name).Append('|')
              .Append(plan.Voltage).Append('|').Append(plan.ControlVoltage).Append('\n');
            foreach (var page in plan.Pages)
            {
                sb.Append("page|").Append(page.Name).Append('|').Append(page.Role).Append('\n');
                foreach (var device in page.Devices)
                {
                    sb.Append("device|").Append(device.Tag).Append('|').Append(device.Kind)
                      .Append('|').Append(device.PartNumber ?? "");
                    AppendSorted(sb, device.Properties);
                    sb.Append('\n');
                }
                foreach (var conn in page.Connections)
                    sb.Append("connection|").Append(conn.Source).Append('|')
                      .Append(conn.Target).Append('|').Append(conn.Potential ?? "").Append('\n');
                foreach (var op in page.Operations)
                {
                    sb.Append("operation|").Append(op.Kind).Append('|').Append(op.Builder)
                      .Append('|').Append(op.Variant).Append('|').Append(op.Structure ?? "");
                    AppendSorted(sb, op.Parameters);
                    sb.Append('\n');
                }
            }
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var hex = new StringBuilder(hash.Length * 2);
                foreach (var b in hash) hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }

        private static HostReport BaseReport(Project project, ProjectPlan plan)
        {
            var operations = 0;
            foreach (var page in plan.Pages) operations += page.Operations.Count;
            return new HostReport
            {
                ProjectName = project.Name,
                PageCount = plan.Pages.Count,
                DeviceCount = plan.DeviceCount,
                ConnectionCount = plan.ConnectionCount,
                OperationCount = operations,
                PlanFingerprint = Fingerprint(plan)
            };
        }

        private static void AppendSorted(StringBuilder sb, IDictionary<string, string> values)
        {
            var keys = new List<string>(values.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (var key in keys)
                sb.Append('|').Append(key).Append('=').Append(values[key]);
        }
    }
}
