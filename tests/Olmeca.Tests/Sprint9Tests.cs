using System;
using System.Linq;
using Olmeca;
using Olmeca.Execution;
using Xunit;

namespace Olmeca.Tests
{
    // Sprint 9: the script-host entry point. DryRun reports, Execute needs
    // an approval bound to the exact plan the dry run showed.
    public class Sprint9Tests
    {
        private static Project Example()
        {
            var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
            p.Page("Power", PageRole.PowerDistribution).Distribution(amps: 63, lines: 2, powerMeter: true);
            p.Page("Motor 1", PageRole.MotorOutput)
             .MotorStarter(1, kw: 5.5, amps: 11.5, start: StartKind.StarDelta);
            p.Page("Motor 2", PageRole.MotorOutput)
             .MotorStarter(2, kw: 7.5, amps: 15.2, start: StartKind.Vfd);
            return p;
        }

        [Fact]
        public void DryRunReportsCountsIssuesAndActions()
        {
            var report = OlmecaHost.DryRun(Example());
            Assert.False(report.Executed);
            Assert.True(report.CanExecute);
            Assert.Equal(0, report.ErrorCount);
            Assert.Equal(3, report.PageCount);
            Assert.Equal(3, report.OperationCount);
            Assert.Equal(3, report.Actions.Count);
            Assert.True(report.DeviceCount > 0);
            Assert.True(report.ConnectionCount > 0);
            Assert.Contains(report.Actions, a => a.Contains("MOTOR_STARTER.ema variant 2"));
            Assert.Contains("Nothing was written", report.ToText());
            Assert.Contains(report.PlanFingerprint, report.ToText());
        }

        [Fact]
        public void DryRunIsStructuredForJsonHosts()
        {
            var data = OlmecaHost.DryRun(Example()).ToDictionary();
            Assert.Equal("SmartPanel", data["project"]);
            Assert.Equal(true, data["can_execute"]);
            Assert.Equal(false, data["executed"]);
            Assert.Equal(64, ((string)data["plan_fingerprint"]).Length);
        }

        [Fact]
        public void DryRunReportsErrorsInsteadOfThrowing()
        {
            var p = new Project("Bad", voltage: 110);
            p.Page("Motor 1", PageRole.MotorOutput).MotorStarter(1, kw: 5.5, amps: 11.5);
            var report = OlmecaHost.DryRun(p);
            Assert.False(report.CanExecute);
            Assert.Contains(report.Issues, i => i.Code == "OLM001");
            // The actions are still listed, so the agent sees the whole picture.
            Assert.Single(report.Actions);
        }

        [Fact]
        public void DryRunReportsUnknownBuilderAsIssue()
        {
            var catalog = new MacroCatalog(); // empty: no builder maps to a macro
            var report = OlmecaHost.DryRun(Example(), catalog);
            Assert.False(report.CanExecute);
            Assert.Contains(report.Issues, i => i.Code == "OLM901");
            Assert.Empty(report.Actions);
        }

        [Fact]
        public void FingerprintIsStableAndChangesWithTheProgram()
        {
            var a = OlmecaHost.DryRun(Example()).PlanFingerprint;
            var b = OlmecaHost.DryRun(Example()).PlanFingerprint;
            Assert.Equal(a, b);

            var changed = Example();
            changed.Page("Motor 3", PageRole.MotorOutput).MotorStarter(3, kw: 1.1, amps: 2.6);
            Assert.NotEqual(a, OlmecaHost.DryRun(changed).PlanFingerprint);
        }

        [Fact]
        public void ExecuteWithoutApprovalRefusesAndTouchesNothing()
        {
            var host = new InMemoryMacroHost();
            Assert.Throws<InvalidOperationException>(
                () => OlmecaHost.Execute(Example(), host, null));
            Assert.Empty(host.Insertions);
            Assert.Empty(host.Pages);
        }

        [Fact]
        public void ExecuteWithApprovalForAnotherPlanRefuses()
        {
            var approved = OlmecaHost.DryRun(Example());
            var approval = WriteApproval.HostGranted(
                "test write gate", "scratch clone", approved.PlanFingerprint);

            var changed = Example();
            changed.Page("Motor 3", PageRole.MotorOutput).MotorStarter(3, kw: 1.1, amps: 2.6);
            var host = new InMemoryMacroHost();
            Assert.Throws<InvalidOperationException>(
                () => OlmecaHost.Execute(changed, host, approval));
            Assert.Empty(host.Insertions);
        }

        [Fact]
        public void ExecuteWithMatchingApprovalInsertsAndReports()
        {
            var project = Example();
            var dry = OlmecaHost.DryRun(project);
            var approval = WriteApproval.HostGranted(
                "test write gate", "scratch clone", dry.PlanFingerprint);

            var host = new InMemoryMacroHost();
            var report = OlmecaHost.Execute(project, host, approval);
            Assert.True(report.Executed);
            Assert.Equal("test write gate", report.ApprovedBy);
            Assert.Equal(dry.Actions.Count, report.Actions.Count);
            Assert.Equal(3, host.Insertions.Count);
        }

        [Fact]
        public void ApprovalDoesNotOverrideABrokenPlan()
        {
            var p = new Project("Bad", voltage: 110);
            p.Page("Motor 1", PageRole.MotorOutput).MotorStarter(1, kw: 5.5, amps: 11.5);
            var dry = OlmecaHost.DryRun(p);
            var approval = WriteApproval.HostGranted(
                "test write gate", "scratch clone", dry.PlanFingerprint);

            var host = new InMemoryMacroHost();
            Assert.Throws<InvalidOperationException>(
                () => OlmecaHost.Execute(p, host, approval));
            Assert.Empty(host.Insertions);
            Assert.Empty(host.Pages);
        }

        [Fact]
        public void RegenerationReportsSkippedStructures()
        {
            var project = Example();
            var dry = OlmecaHost.DryRun(project);
            var approval = WriteApproval.HostGranted(
                "test write gate", "scratch clone", dry.PlanFingerprint);

            var host = new InMemoryMacroHost();
            host.Structures.Add("=MOTOR1+CAB");
            var report = OlmecaHost.Execute(project, host, approval);
            Assert.Single(report.Skipped);
            Assert.Equal(2, report.Actions.Count);
            Assert.Contains("not duplicated", report.ToText());
        }
    }
}
