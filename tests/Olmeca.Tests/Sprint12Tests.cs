using System;
using System.Linq;
using Olmeca;
using Olmeca.Execution;
using Olmeca.Layout;
using Xunit;

namespace Olmeca.Tests
{
    public class Sprint12Tests
    {
        // Small example: power + one direct motor output + terminal strip.
        // 5 + 6 + 5 = 16 devices, 7 + 7 + 0 = 14 connections, 3 pages.
        private static ProjectPlan SmallPlan()
        {
            var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
            p.Page("Power", PageRole.PowerDistribution)
             .Distribution(amps: 63, lines: 2, powerMeter: true);
            p.Page("Motor 1", PageRole.MotorOutput)
             .MotorStarter(1, kw: 5.5, amps: 11.5, start: StartKind.Direct);
            p.Page("Terminals", PageRole.Terminals).Terminals("-X1", count: 4);
            return p.EnsureValid();
        }

        [Fact]
        public void DryRunTouchesNoHost()
        {
            var plan = SmallPlan();
            var host = new InMemorySymbolHost();
            var report = new SymbolPlanExecutor().Execute(plan, host, dryRun: true);

            Assert.True(report.DryRun);
            Assert.Equal(plan.DeviceCount, report.CreatedCount);
            Assert.Empty(report.Skipped);
            Assert.Contains(report.Actions, a => a.Contains("RegenerateConnections"));
            Assert.Contains(report.Actions, a => a.Contains("ApplyCrossReferences"));
            // Purity: not even a page or an idempotence probe reached the host.
            Assert.Empty(host.Pages);
            Assert.Empty(host.Functions);
            Assert.Empty(host.Tags);
            Assert.Empty(host.Structures);
            Assert.Empty(host.RegeneratedPages);
            Assert.Empty(host.CrossReferencesApplied);
        }

        [Fact]
        public void RegenerationIsIdempotent()
        {
            var plan = SmallPlan();
            var host = new InMemorySymbolHost();
            var executor = new SymbolPlanExecutor();

            var first = executor.Execute(plan, host);
            Assert.Equal(plan.DeviceCount, first.CreatedCount);
            Assert.Empty(first.Skipped);

            var second = executor.Execute(plan, host);
            Assert.Equal(0, second.CreatedCount);
            Assert.Equal(plan.DeviceCount, second.Skipped.Count);
            Assert.Equal(plan.DeviceCount, host.Functions.Count);
            // Nothing created the second time, so nothing regenerated.
            Assert.Equal(plan.Pages.Count, host.RegeneratedPages.Count);
        }

        [Fact]
        public void ExistingStructureSkipsOnlyItsDevices()
        {
            var plan = SmallPlan();
            var host = new InMemorySymbolHost();
            host.Structures.Add("=MOTOR1");

            var report = new SymbolPlanExecutor().Execute(plan, host);

            // =MOTOR1-Q1/-KM1/-X1/-DO/-DI are skipped; +FLD-M1 is not.
            Assert.Equal(5, report.Skipped.Count);
            Assert.Equal(plan.DeviceCount - 5, report.CreatedCount);
            Assert.Contains(host.Functions, f => f.Tag == "+FLD-M1");
            Assert.DoesNotContain(host.Functions, f => f.Tag == "=MOTOR1-KM1");
        }

        [Fact]
        public void MissingSymbolFailsLoudlyBeforeWriting()
        {
            var p = new Project("X");
            p.Page("Page").Device("-K1", "contactor").Device("-Q1", "motor_breaker");
            var catalog = new SymbolCatalog().Add("contactor", "USERLIB", "KM", 0);
            var host = new InMemorySymbolHost();
            var executor = new SymbolPlanExecutor(catalog);

            var ex = Assert.Throws<InvalidOperationException>(
                () => executor.Execute(p.BuildPlan(), host));
            Assert.Contains("motor_breaker", ex.Message);
            Assert.Throws<InvalidOperationException>(
                () => executor.Execute(p.BuildPlan(), null, dryRun: true));
            // Preflight: the host was never touched.
            Assert.Empty(host.Pages);
            Assert.Empty(host.Functions);
        }

        [Fact]
        public void AlignedConnectionSharesConnectionAxis()
        {
            var p = new Project("X");
            p.Page("Page").Device("-Q1", "motor_breaker").Device("-KM1", "contactor")
             .Connect("-Q1:2", "-KM1:1", "L1");
            var plan = p.BuildPlan();
            var placements = new LayoutEngine().Place(plan);

            var check = new SymbolPlanExecutor().VerifyConnections(plan, placements);
            Assert.Equal(1, check.PlannedCount);
            Assert.Equal(1, check.AlignedCount);
            Assert.Empty(check.Issues);
            Assert.Empty(check.CrossColumnConnections);
            Assert.Empty(check.InterruptionPoints);
        }

        [Fact]
        public void UnplacedEndpointAndShiftedAxisAreReported()
        {
            var p = new Project("X");
            var page = p.Page("Page");
            page.Device("-Q1", "motor_breaker").Device("-KM1", "contactor")
                .Connect("-Q1:2", "-KM1:1", "L1");
            // Same column, different width: the connection axis shifts.
            page.Plan.Devices[1].WidthMm = 90;
            var plan = p.BuildPlan();
            var placements = new LayoutEngine().Place(plan);
            var executor = new SymbolPlanExecutor();

            var check = executor.VerifyConnections(plan, placements);
            Assert.Equal(0, check.AlignedCount);
            Assert.Contains(check.Issues, i => i.Code == "OLM042" &&
                                               i.Severity == IssueSeverity.Warning);

            var partial = executor.VerifyConnections(plan, placements.Take(1).ToList());
            Assert.Contains(partial.Issues, i => i.Code == "OLM041" &&
                                                 i.Severity == IssueSeverity.Error);
            Assert.True(partial.HasErrors);
        }

        [Fact]
        public void MultiColumnPotentialNeedsInterruptionPoints()
        {
            var p = new Project("X");
            var page = p.Page("Page");
            for (var i = 1; i <= 6; i++) page.Device("-K" + i, "contactor");
            page.Connect("-K1:1", "-K6:1", "L1"); // first to last column
            page.Connect("-K1:2", "-K2:2", "L2"); // same column, aligned
            var plan = p.BuildPlan();

            var report = new SymbolPlanExecutor().Execute(plan, null, dryRun: true);

            Assert.Equal(2, report.Connections.PlannedCount);
            Assert.Equal(1, report.Connections.AlignedCount);
            Assert.Single(report.Connections.CrossColumnConnections);
            var jump = Assert.Single(report.Connections.InterruptionPoints);
            Assert.Equal("L1", jump.Potential);
            Assert.True(jump.ConnectionXs.Count > 1);
            Assert.Contains(report.Actions, a => a.Contains("interruption points"));
        }

        [Fact]
        public void CountsMatchTheSmallExamplePlan()
        {
            var plan = SmallPlan();
            Assert.Equal(16, plan.DeviceCount);
            Assert.Equal(14, plan.ConnectionCount);

            var host = new InMemorySymbolHost();
            var report = new SymbolPlanExecutor().Execute(plan, host);

            Assert.Equal(plan.DeviceCount, report.CreatedCount);
            Assert.Equal(plan.DeviceCount, host.Functions.Count);
            Assert.Equal(plan.DeviceCount, report.CrossReferences.Count);
            Assert.Equal(plan.DeviceCount, host.CrossReferencesApplied.Count);
            Assert.Equal(plan.Pages.Count, host.RegeneratedPages.Count);
            Assert.Equal(plan.ConnectionCount, report.Connections.PlannedCount);
            Assert.False(report.Connections.HasErrors);

            var contactor = Assert.Single(report.Operations,
                op => op.Tag == "=MOTOR1-KM1");
            Assert.Equal("contactor", contactor.Kind);
            Assert.Equal("OLMECA", contactor.Symbol.Library);
            Assert.Equal("contactor", contactor.Symbol.SymbolName);
            Assert.Equal("=MOTOR1", contactor.Structure);
            Assert.True(contactor.Properties.ContainsKey("kw"));
        }

        [Fact]
        public void DefaultCatalogCoversTheExampleKinds()
        {
            var catalog = SymbolCatalog.Default();
            Assert.Equal(25, catalog.Count);
            foreach (var kind in new[]
            {
                "main_breaker", "power_meter", "line_breaker", "earth_bar",
                "motor_breaker", "fuses", "thermal_relay", "contactor",
                "timer", "vfd", "motor", "plc_di16", "plc_do16", "plc_di",
                "plc_do", "plc_channel", "terminal_strip", "terminal",
                "lamp_power", "lamp_running", "lamp_fault",
                "selector_man_0_auto", "pushbutton_start", "pushbutton_stop",
                "emergency_stop"
            })
            {
                SymbolCatalogEntry entry;
                Assert.True(catalog.TryGet(kind, out entry), kind);
                Assert.Equal(kind, entry.SymbolName);
            }
        }
    }
}
