using System.Linq;
using Olmeca;
using Xunit;

namespace Olmeca.Tests
{
    public class Sprint1Tests
    {
        private static Project Example()
        {
            var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
            p.Page("Alimentacion", PageRole.PowerDistribution).Distribution(amps: 63, lines: 2, powerMeter: true);
            var motores = new[]
            {
                (1, 0.75, 1.9, StartKind.Direct),
                (2, 5.5, 11.5, StartKind.StarDelta),
                (3, 7.5, 15.2, StartKind.Vfd),
                (4, 2.2, 5.0, StartKind.Reversing)
            };
            foreach (var m in motores)
                p.Page("Motor " + m.Item1, PageRole.MotorOutput)
                 .MotorStarter(m.Item1, kw: m.Item2, amps: m.Item3, start: m.Item4);
            return p;
        }

        [Fact]
        public void ExampleBuildsExpectedPlan()
        {
            var plan = Example().EnsureValid();
            Assert.Equal(5, plan.Pages.Count);
            Assert.True(plan.DeviceCount >= 30);
            Assert.True(plan.ConnectionCount >= 28);
        }

        [Fact]
        public void MotorVariantsBecomeMacroVariants()
        {
            var plan = Example().BuildPlan();
            var variants = plan.Pages.Skip(1)
                .Select(pg => pg.Operations.Single().Variant).ToArray();
            Assert.Equal(new[] { 0, 2, 3, 1 }, variants);
        }

        [Fact]
        public void StarDeltaHasThreeContactorsAndTimer()
        {
            var plan = Example().BuildPlan();
            var kinds = plan.Pages[2].Devices.Select(d => d.Kind).ToList();
            Assert.Equal(3, kinds.Count(k => k == "contactor"));
            Assert.Contains("timer", kinds);
        }

        [Fact]
        public void DuplicateTagIsError()
        {
            var p = new Project("X");
            p.Page("A").Device("-K1", "relay").Device("-K1", "relay");
            Assert.Contains(p.Check(), i => i.Code == "OLM004");
        }

        [Fact]
        public void InvalidVoltageIsError()
        {
            var p = new Project("X", voltage: 690);
            Assert.Contains(p.Check(), i => i.Code == "OLM001");
        }

        [Fact]
        public void ConnectionToMissingDeviceIsError()
        {
            var p = new Project("X");
            p.Page("A").Device("-K1", "relay").Connect("-K1:1", "-K9:1", "+24V");
            Assert.Contains(p.Check(), i => i.Code == "OLM006");
        }

        [Fact]
        public void UndersizedCableIsError()
        {
            var p = new Project("X");
            p.Page("M", PageRole.MotorOutput)
             .MotorStarter(1, kw: 15, amps: 30, cableMm2: 1.5);
            Assert.Contains(p.Check(), i => i.Code == "OLM021");
        }
    }
}
