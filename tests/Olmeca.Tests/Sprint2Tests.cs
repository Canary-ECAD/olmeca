using System.Linq;
using Olmeca;
using Olmeca.Eplan2026;
using Olmeca.Execution;
using Xunit;

namespace Olmeca.Tests
{
    public class Sprint2Tests
    {
        private static ProjectPlan Plan()
        {
            var p = new Project("SmartPanel");
            p.Page("Alimentacion", PageRole.PowerDistribution).Distribution(amps: 63);
            p.Page("Motor 1", PageRole.MotorOutput).MotorStarter(1, kw: 5.5, amps: 11.5, start: StartKind.StarDelta);
            p.Page("Motor 2", PageRole.MotorOutput).MotorStarter(2, kw: 7.5, amps: 15.2, start: StartKind.Vfd);
            return p.EnsureValid();
        }

        [Fact]
        public void DryRunDoesNotTouchHost()
        {
            var host = new InMemoryMacroHost();
            var report = new MacroPlanExecutor().Execute(Plan(), host, dryRun: true);
            Assert.True(report.DryRun);
            Assert.Equal(3, report.Actions.Count);
            Assert.Empty(host.Insertions);
            Assert.Empty(host.Pages);
        }

        [Fact]
        public void ExecuteInsertsMacrosWithVariants()
        {
            var host = new InMemoryMacroHost();
            var report = new MacroPlanExecutor().Execute(Plan(), host);
            Assert.Equal(3, report.Actions.Count);
            Assert.Contains(host.Insertions, i => i.Contains("MOTOR_STARTER.ema v2"));
            Assert.Contains(host.Insertions, i => i.Contains("MOTOR_STARTER.ema v3"));
            Assert.Contains(host.Insertions, i => i.Contains("DISTRIBUTION.emp"));
        }

        [Fact]
        public void RegeneratingDoesNotDuplicateExistingStructures()
        {
            var host = new InMemoryMacroHost();
            host.Structures.Add("=MOTOR1+CAB");
            var report = new MacroPlanExecutor().Execute(Plan(), host);
            Assert.Single(report.Skipped);
            Assert.Equal(2, report.Actions.Count);
        }

        [Fact]
        public void UnknownBuilderFailsLoudly()
        {
            var plan = Plan();
            plan.Pages[0].Operations.Add(new OperationPlan(OperationKind.InsertWindowMacro, "NoExiste", 0));
            Assert.Throws<System.InvalidOperationException>(
                () => new MacroPlanExecutor().Execute(plan, new InMemoryMacroHost(), dryRun: true));
        }

        [Fact]
        public void Adapter2026DeclaresStableTarget()
        {
            Assert.Equal("2026", Eplan2026Info.EplanVersion);
            Assert.Equal("u.dll", Eplan2026Info.AssemblySuffix);
        }
    }
}
