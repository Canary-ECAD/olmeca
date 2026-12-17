using System.Linq;
using Olmeca;
using Xunit;

namespace Olmeca.Tests
{
    public class Sprint3Tests
    {
        [Fact]
        public void PlcIoAddsChannelsWithAddresses()
        {
            var p = new Project("X");
            p.Page("PLC", PageRole.PlcIo).PlcIo("-A2", "plc_di16", new[]
            {
                new PlcSignal("I0.0", "Marcha"), new PlcSignal("I0.1", "Paro")
            });
            var plan = p.EnsureValid();
            Assert.Equal(2, plan.Pages[0].Devices.Count(d => d.Kind == "plc_channel"));
        }

        [Fact]
        public void DuplicatePlcAddressIsError()
        {
            var p = new Project("X");
            p.Page("PLC", PageRole.PlcIo)
             .PlcIo("-A2", "plc_di16", new[] { new PlcSignal("I0.0", "A") })
             .PlcIo("-A3", "plc_di16", new[] { new PlcSignal("I0.0", "B") });
            Assert.Contains(p.Check(), i => i.Code == "OLM030");
        }

        [Fact]
        public void DuplicateTerminalIsError()
        {
            var p = new Project("X");
            p.Page("B", PageRole.Terminals).Terminals("-X1", 4).Terminals("-X1", 4);
            Assert.Contains(p.Check(), i => i.Code == "OLM032");
        }

        [Fact]
        public void TerminalsAreNumberedFromStart()
        {
            var p = new Project("X");
            p.Page("B", PageRole.Terminals).Terminals("-X1", count: 3, start: 10);
            var tags = p.BuildPlan().Pages[0].Devices.Select(d => d.Tag).ToList();
            Assert.Contains("-X1:10", tags);
            Assert.Contains("-X1:12", tags);
        }

        [Fact]
        public void SelectorAndSignallingBuild()
        {
            var p = new Project("X");
            p.Page("Puerta").SelectorMan0Auto().Signalling();
            var kinds = p.EnsureValid().Pages[0].Devices.Select(d => d.Kind).ToList();
            Assert.Contains("selector_man_0_auto", kinds);
            Assert.Contains("emergency_stop", kinds);
            Assert.Contains("lamp_fault", kinds);
        }

        [Fact]
        public void FusesAndThermalProtectionVariant()
        {
            var p = new Project("X");
            p.Page("M", PageRole.MotorOutput).MotorStarter(1, kw: 5.5, amps: 11.5,
                protection: ProtectionKind.FusesAndThermal,
                control: ControlKind.SelectorMan0Auto);
            var kinds = p.EnsureValid().Pages[0].Devices.Select(d => d.Kind).ToList();
            Assert.Contains("fuses", kinds);
            Assert.Contains("thermal_relay", kinds);
            Assert.Contains("selector_man_0_auto", kinds);
        }
    }
}
