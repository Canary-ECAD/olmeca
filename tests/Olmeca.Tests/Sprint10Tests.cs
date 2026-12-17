using System;
using System.IO;
using System.Linq;
using Olmeca;
using Xunit;

namespace Olmeca.Tests
{
    public class Sprint10Tests
    {
        private static string Resolve(PartsCatalog catalog, string kind,
            double? kw = null, double? amps = null)
        {
            string partNumber;
            return catalog.TryResolve(kind, kw, amps, out partNumber) ? partNumber : null;
        }

        [Fact]
        public void RangeBoundariesAreInclusiveAndSmallestFrameWins()
        {
            var catalog = PartsCatalog.Default();
            Assert.Equal("PLACEHOLDER-CONTACTOR-4KW", Resolve(catalog, "contactor", kw: 0.75));
            Assert.Equal("PLACEHOLDER-CONTACTOR-4KW", Resolve(catalog, "contactor", kw: 4));
            // 7.5 is in both 4-7.5 and 7.5-11: the smaller frame wins.
            Assert.Equal("PLACEHOLDER-CONTACTOR-7.5KW", Resolve(catalog, "contactor", kw: 7.5));
            Assert.Equal("PLACEHOLDER-CONTACTOR-11KW", Resolve(catalog, "contactor", kw: 7.6));
            Assert.Equal("PLACEHOLDER-CONTACTOR-37KW", Resolve(catalog, "contactor", kw: 37));
            // Above the largest frame there is no guess, only no match.
            Assert.Null(Resolve(catalog, "contactor", kw: 45));
            // A kW-constrained entry cannot claim a device without kW.
            Assert.Null(Resolve(catalog, "contactor"));
            // Kind matching is case-insensitive.
            Assert.Equal("PLACEHOLDER-CONTACTOR-4KW", Resolve(catalog, "Contactor", kw: 2));
        }

        [Fact]
        public void ExactMatchBeatsRangeAndBothDimensionsBeatOne()
        {
            var catalog = new PartsCatalog()
                .Add("contactor", "RANGE", minKw: 4, maxKw: 7.5)
                .AddExact("contactor", "EXACT", kw: 5.5)
                .Add("vfd", "KW-ONLY", minKw: 0, maxKw: 15)
                .Add("vfd", "KW-AND-AMPS", minKw: 0, maxKw: 15, minAmps: 0, maxAmps: 32);
            Assert.Equal("EXACT", Resolve(catalog, "contactor", kw: 5.5));
            Assert.Equal("RANGE", Resolve(catalog, "contactor", kw: 5.6));
            Assert.Equal("KW-AND-AMPS", Resolve(catalog, "vfd", kw: 7.5, amps: 16));
            // Without amps the two-dimension entry cannot match.
            Assert.Equal("KW-ONLY", Resolve(catalog, "vfd", kw: 7.5));
        }

        [Fact]
        public void NoMatchIsOlm050WarningAndExemptKindsStaySilent()
        {
            var p = new Project("X");
            p.Page("M", PageRole.MotorOutput)
             .MotorStarter(1, kw: 90, amps: 160) // contactor above catalog
             .Device("-Z1", "mystery_device");
            var plan = p.BuildPlan();
            var issues = PartsCatalog.Default().Check(plan);
            Assert.Contains(issues, i => i.Code == "OLM050" &&
                i.Severity == IssueSeverity.Warning && i.Message.Contains("KM1"));
            Assert.Contains(issues, i => i.Code == "OLM050" && i.Message.Contains("-Z1"));
            // The motor and the PLC channels are exempt by default.
            Assert.DoesNotContain(issues, i => i.Message.Contains("+FLD-M1"));
            Assert.DoesNotContain(issues, i => i.Message.Contains("-DO"));
            // Check is pure: nothing was assigned.
            Assert.All(plan.Pages[0].Devices, d => Assert.Null(d.PartNumber));
        }

        [Fact]
        public void ResolvableDeviceDoesNotWarnBeforeApply()
        {
            var p = new Project("X");
            p.Page("M", PageRole.MotorOutput).MotorStarter(1, kw: 5.5, amps: 11.5);
            Assert.Empty(PartsCatalog.Default().Check(p.BuildPlan()));
        }

        [Fact]
        public void LaterEntryOverridesEqualSpecificity()
        {
            var catalog = PartsCatalog.Default()
                .Add("lamp_running", "USER-LAMP-GREEN")
                .Add("contactor", "USER-CONTACTOR-7.5KW", minKw: 4, maxKw: 7.5);
            Assert.Equal("USER-LAMP-GREEN", Resolve(catalog, "lamp_running"));
            Assert.Equal("USER-CONTACTOR-7.5KW", Resolve(catalog, "contactor", kw: 5.5));
            // Other ranges keep the default entries.
            Assert.Equal("PLACEHOLDER-CONTACTOR-4KW", Resolve(catalog, "contactor", kw: 2));
        }

        [Fact]
        public void LoadFromTempFileWithCommentsHeaderAndCommaDecimals()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path,
                    "# my articles\n" +
                    "kind | part_number | min_kw | max_kw | min_amps | max_amps\n" +
                    "contactor | MY-CONTACTOR-S |  | 5,5 |  |\n" +
                    "contactor | MY-CONTACTOR-L | 5,5 | 22 |  |\n" +
                    "lamp_fault | MY-LAMP-RED\n" +
                    "exempt | mystery_device\n");
                var catalog = PartsCatalog.LoadFile(path);
                Assert.Equal("MY-CONTACTOR-S", Resolve(catalog, "contactor", kw: 5.5));
                Assert.Equal("MY-CONTACTOR-L", Resolve(catalog, "contactor", kw: 11));
                Assert.Equal("MY-LAMP-RED", Resolve(catalog, "lamp_fault"));
                Assert.True(catalog.IsExempt("mystery_device"));
                // Round-trip through ToText resolves identically.
                var again = PartsCatalog.Parse(catalog.ToText());
                Assert.Equal("MY-CONTACTOR-L", Resolve(again, "contactor", kw: 11));
                Assert.True(again.IsExempt("mystery_device"));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void MalformedCatalogLineFailsWithLineNumber()
        {
            var ex = Assert.Throws<FormatException>(() => PartsCatalog.Parse(
                "contactor | OK-1\ncontactor | BAD | not-a-number\n"));
            Assert.Contains("line 2", ex.Message);
            Assert.Throws<FormatException>(() => PartsCatalog.Parse(
                "contactor | BAD | 11 | 4\n")); // min above max
        }

        [Fact]
        public void ApplyFillsPlanAndReportsUnresolved()
        {
            var p = new Project("SmartPanel");
            p.Page("Power", PageRole.PowerDistribution).Distribution(amps: 63, lines: 2, powerMeter: true);
            p.Page("Motors", PageRole.MotorOutput)
             .MotorStarter(1, kw: 5.5, amps: 11.5)
             .Device("-Z1", "mystery_device")
             .Device("-H9", "lamp_running", partNumber: "HAND-SET-LAMP");
            var plan = p.EnsureValid();

            var report = PartsCatalog.Default().Apply(plan);
            var devices = plan.Pages.SelectMany(page => page.Devices).ToList();

            // Amps ranges, incl. motor_breaker via its rated_a property.
            Assert.Equal("PLACEHOLDER-MAIN-BREAKER-63A",
                devices.Single(d => d.Tag == "-Q0").PartNumber);
            Assert.Equal("PLACEHOLDER-MOTOR-BREAKER-16A",
                devices.Single(d => d.Kind == "motor_breaker").PartNumber);
            Assert.Equal("PLACEHOLDER-CONTACTOR-7.5KW",
                devices.Single(d => d.Kind == "contactor").PartNumber);
            // A hand-set part number is never overwritten.
            Assert.Equal("HAND-SET-LAMP", devices.Single(d => d.Tag == "-H9").PartNumber);
            Assert.Equal(1, report.AlreadySetCount);
            Assert.True(report.AssignedCount > 0);
            Assert.Contains(report.Assignments, a => a.Contains("PLACEHOLDER-CONTACTOR-7.5KW"));
            // Only the unknown kind is unresolved; motor/channels exempt.
            var unresolved = Assert.Single(report.Unresolved);
            Assert.Equal("-Z1", unresolved.Tag);
            // After Apply, OLM050 agrees: one warning, for -Z1.
            var issues = PartsCatalog.Default().Check(plan);
            var issue = Assert.Single(issues);
            Assert.Equal("OLM050", issue.Code);
            Assert.Contains("-Z1", issue.Message);
        }

        [Fact]
        public void RequireTurnsExemptionOff()
        {
            var p = new Project("X");
            p.Page("M", PageRole.MotorOutput).MotorStarter(1, kw: 5.5, amps: 11.5);
            var catalog = PartsCatalog.Default().Require("motor");
            Assert.Contains(catalog.Check(p.BuildPlan()),
                i => i.Code == "OLM050" && i.Message.Contains("+FLD-M1"));
        }
    }
}
