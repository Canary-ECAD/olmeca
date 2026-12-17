using System.Linq;
using Olmeca;
using Olmeca.Execution;
using Xunit;

namespace Olmeca.Tests
{
    // Sprint 11: macro presence preflight for desktop hosts (Bochica).
    // Missing macros are a plain-language message, checked locally only.
    public class Sprint11Tests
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

        private static string Resolve(string path)
        {
            return path.Replace("$(MD_MACROS)", @"C:\EPLAN\Macros");
        }

        [Fact]
        public void AllMacrosPresentIsOk()
        {
            var report = MacroPreflight.CheckProject(
                Example(), resolvePath: Resolve, fileExists: path => true);
            Assert.True(report.Ok);
            Assert.Equal(0, report.MissingCount);
            Assert.Contains("are present", report.ToText());
        }

        [Fact]
        public void SameMacroForSeveralMotorsIsCheckedOnce()
        {
            var report = MacroPreflight.CheckProject(
                Example(), resolvePath: Resolve, fileExists: path => true);
            // Distribution + one MOTOR_STARTER.ema shared by both motors.
            Assert.Equal(2, report.Files.Count);
            var motor = report.Files.Single(f => f.Builder == "MotorStarter");
            Assert.Equal(new[] { 2, 3 }, motor.Variants.ToArray());
            Assert.Equal(new[] { "Motor 1", "Motor 2" }, motor.Pages.ToArray());
        }

        [Fact]
        public void MissingMacroIsExplainedInPlainLanguage()
        {
            var report = MacroPreflight.CheckProject(
                Example(), resolvePath: Resolve,
                fileExists: path => !path.Contains("MOTOR_STARTER"));
            Assert.False(report.Ok);
            Assert.Equal(1, report.MissingCount);
            var missing = report.Files.Single(f => !f.Ok);
            Assert.Equal(MacroFileStatus.Missing, missing.Status);
            Assert.Equal(@"C:\EPLAN\Macros\Olmeca\MOTOR_STARTER.ema", missing.ResolvedPath);
            var text = report.ToText();
            Assert.Contains("cannot generate yet", text);
            Assert.Contains("Nothing was written", text);
            Assert.Contains("never downloads macros", text);
        }

        [Fact]
        public void UnresolvedVariableIsReportedNotStated()
        {
            var stated = false;
            var report = MacroPreflight.CheckProject(
                Example(), resolvePath: null,
                fileExists: path => { stated = true; return true; });
            Assert.False(report.Ok);
            Assert.False(stated);
            Assert.All(report.Files,
                f => Assert.Equal(MacroFileStatus.UnresolvedVariable, f.Status));
            Assert.Contains("not resolved", report.ToText());
        }

        [Fact]
        public void BuilderWithoutCatalogEntryIsReported()
        {
            var catalog = new MacroCatalog()
                .Add("Distribution", OperationKind.InsertPageMacro, @"C:\Macros\DISTRIBUTION.emp");
            var report = MacroPreflight.CheckProject(
                Example(), catalog, fileExists: path => true);
            var motor = report.Files.Single(f => f.Builder == "MotorStarter");
            Assert.Equal(MacroFileStatus.NoCatalogEntry, motor.Status);
            Assert.Null(motor.CatalogPath);
            Assert.False(report.Ok);
        }

        [Fact]
        public void VariantInFilePatternChecksEachFile()
        {
            var catalog = new MacroCatalog()
                .Add("Distribution", OperationKind.InsertPageMacro, @"C:\Macros\DISTRIBUTION.emp")
                .Add("MotorStarter", OperationKind.InsertWindowMacro, @"C:\Macros\MOTOR_{variant}.ema");
            var report = MacroPreflight.CheckProject(
                Example(), catalog,
                fileExists: path => !path.Contains("MOTOR_3"));
            Assert.Equal(3, report.Files.Count);
            Assert.Equal(1, report.MissingCount);
            Assert.Contains(report.Files,
                f => f.ResolvedPath == @"C:\Macros\MOTOR_3.ema" && !f.Ok);
        }

        [Fact]
        public void FirstRunCatalogCheckCoversEveryKnownBuilder()
        {
            var report = MacroPreflight.CheckCatalog(
                resolvePath: Resolve, fileExists: path => true);
            Assert.True(report.Ok);
            Assert.Equal(MacroPreflight.KnownBuilders.Length, report.Files.Count);

            var empty = MacroPreflight.CheckCatalog(
                new MacroCatalog(), resolvePath: Resolve, fileExists: path => true);
            Assert.False(empty.Ok);
            Assert.Equal(MacroPreflight.KnownBuilders.Length, empty.MissingCount);
        }

        [Fact]
        public void PreflightIsStructuredForJsonHosts()
        {
            var data = MacroPreflight.CheckProject(
                Example(), resolvePath: Resolve, fileExists: path => false).ToDictionary();
            Assert.Equal(false, data["ok"]);
            Assert.Equal(2, data["missing"]);
            Assert.Contains("cannot generate yet", (string)data["message"]);
        }
    }
}
