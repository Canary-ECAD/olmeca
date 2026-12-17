using Olmeca;
using Olmeca.Eplan2026;
using Olmeca.Eplan2027;
using Olmeca.Execution;
using Xunit;

namespace Olmeca.Tests
{
    public class Sprint5Tests
    {
        [Fact]
        public void Adapter2027DeclaresNet8Target()
        {
            Assert.Equal("2027", Eplan2027Info.EplanVersion);
            Assert.Equal("Netu.dll", Eplan2027Info.AssemblySuffix);
            Assert.NotEqual(Eplan2026Info.AssemblySuffix, Eplan2027Info.AssemblySuffix);
        }

        [Fact]
        public void SameCorePlanRunsThrough2027Executor()
        {
            // El mismo ejemplo del Sprint 3, sin tocar el núcleo.
            var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
            p.Page("Alimentacion", PageRole.PowerDistribution).Distribution(amps: 63, lines: 2, powerMeter: true);
            p.Page("Motor 1", PageRole.MotorOutput)
             .MotorStarter(1, kw: 5.5, amps: 11.5, start: StartKind.StarDelta);
            p.Page("PLC", PageRole.PlcIo)
             .PlcIo("-A2", "plc_di16", new[] { new PlcSignal("I0.0", "Marcha") });
            p.Page("Borneros", PageRole.Terminals).Terminals("-X1", count: 24);

            var host = new InMemoryMacroHost();
            var report = Eplan2027Info.CreateExecutor().Execute(p.EnsureValid(), host);
            Assert.Equal(4, report.Actions.Count);
            Assert.Equal(4, host.Insertions.Count);
        }
    }
}
