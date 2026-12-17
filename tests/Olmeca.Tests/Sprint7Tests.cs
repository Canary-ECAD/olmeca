using System;
using System.IO;
using System.Linq;
using Olmeca;
using Olmeca.Execution;
using Xunit;

namespace Olmeca.Tests
{
    // Sprint 7: macro contract manifest + folder validator.
    // No EPLAN: fake files in a temp directory. These tests prove
    // the contract data and the file-name check only; they do not
    // prove any real macro exists or contains the right devices.
    public class Sprint7Tests : IDisposable
    {
        private readonly string _root;

        public Sprint7Tests()
        {
            _root = Path.Combine(Path.GetTempPath(),
                "olmeca-sprint7-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        public void Dispose()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private void FakeMacro(string directory, string fileName, string content = "fake")
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, fileName), content);
        }

        private void FakeAllContractFiles(string directory)
        {
            foreach (var file in MacroContract.Files())
                FakeMacro(directory, file.FileName);
        }

        [Fact]
        public void ManifestListsTheFiveContractFiles()
        {
            var files = MacroContract.Files();
            Assert.Equal(5, files.Count);
            Assert.Equal(
                new[] { "DISTRIBUTION.emp", "MOTOR_STARTER.ema", "PLC_IO.ema",
                        "TERMINALS.ema", "SIGNALLING.ems" },
                files.Select(f => f.FileName).ToArray());
            Assert.True(MacroContract.ContractVersion >= 1);
        }

        [Fact]
        public void ManifestMatchesDefaultCatalog()
        {
            var catalog = MacroCatalog.Default();
            foreach (var file in MacroContract.Files())
            {
                MacroCatalogEntry entry;
                Assert.True(catalog.TryGet(file.Builder, out entry), file.Builder);
                Assert.Equal(file.Kind, entry.Kind);
                Assert.Equal(file.CatalogPath, entry.FileFor(0));
                Assert.Equal(@"Olmeca\" + file.FileName, file.RelativePath);
            }
        }

        [Fact]
        public void VariantIndicesMatchWhatBuildersEmit()
        {
            Assert.Equal(new[] { 0, 1 },
                MacroContract.ForBuilder("Distribution").Variants.Select(v => v.Variant).ToArray());
            Assert.Equal(new[] { 0, 1, 2, 3 },
                MacroContract.ForBuilder("MotorStarter").Variants.Select(v => v.Variant).ToArray());
            Assert.Equal(new[] { 0 },
                MacroContract.ForBuilder("PlcIo").Variants.Select(v => v.Variant).ToArray());
            Assert.Equal(new[] { 0 },
                MacroContract.ForBuilder("Terminals").Variants.Select(v => v.Variant).ToArray());
            Assert.Equal(new[] { 0, 1 },
                MacroContract.ForBuilder("Signalling").Variants.Select(v => v.Variant).ToArray());
            Assert.Null(MacroContract.ForBuilder("DoesNotExist"));
        }

        [Fact]
        public void EveryVariantDeclaresDevices()
        {
            foreach (var file in MacroContract.Files())
                foreach (var variant in file.Variants)
                {
                    Assert.NotEmpty(variant.Devices);
                    Assert.All(variant.Devices, d =>
                    {
                        Assert.False(string.IsNullOrEmpty(d.TagPattern));
                        Assert.False(string.IsNullOrEmpty(d.Kind));
                        if (d.Optional) Assert.False(string.IsNullOrEmpty(d.Note));
                    });
                }
        }

        [Fact]
        public void DeviceSetsFollowTheBuilders()
        {
            var distribution = MacroContract.ForBuilder("Distribution");
            Assert.DoesNotContain(distribution.Variant(0).Devices, d => d.Kind == "power_meter");
            Assert.Contains(distribution.Variant(1).Devices,
                d => d.TagPattern == "-P1" && d.Kind == "power_meter");
            Assert.Contains(distribution.Variant(0).Devices, d => d.Kind == "main_breaker");
            Assert.Contains(distribution.Variant(0).Devices, d => d.Kind == "earth_bar");

            var motor = MacroContract.ForBuilder("MotorStarter");
            Assert.Equal(1, motor.Variant(0).Devices.Count(d => d.Kind == "contactor"));
            Assert.Equal(2, motor.Variant(1).Devices.Count(d => d.Kind == "contactor"));
            Assert.Equal(3, motor.Variant(2).Devices.Count(d => d.Kind == "contactor"));
            Assert.Contains(motor.Variant(2).Devices, d => d.Kind == "timer");
            Assert.DoesNotContain(motor.Variant(3).Devices, d => d.Kind == "contactor");
            Assert.Contains(motor.Variant(3).Devices, d => d.Kind == "vfd");
            foreach (var variant in motor.Variants)
            {
                Assert.Contains(variant.Devices, d => d.Kind == "motor");
                Assert.Contains(variant.Devices, d => d.Kind == "terminal_strip");
                // Protection alternatives are optional in every variant.
                Assert.Contains(variant.Devices, d => d.Kind == "motor_breaker" && d.Optional);
                Assert.Contains(variant.Devices, d => d.Kind == "thermal_relay" && d.Optional);
            }

            var signalling = MacroContract.ForBuilder("Signalling");
            Assert.Contains(signalling.Variant(0).Devices, d => d.Kind == "lamp_fault");
            Assert.Contains(signalling.Variant(1).Devices, d => d.Kind == "selector_man_0_auto");
            Assert.Contains(signalling.Variant(1).Devices,
                d => d.Kind == "emergency_stop" && d.Optional);
        }

        [Fact]
        public void ParametersAreClassified()
        {
            foreach (var file in MacroContract.Files())
            {
                Assert.NotEmpty(file.Parameters);
                Assert.All(file.Parameters, p =>
                {
                    Assert.False(string.IsNullOrEmpty(p.Name));
                    Assert.False(string.IsNullOrEmpty(p.Description));
                    Assert.True(Enum.IsDefined(typeof(MacroParameterKind), p.Kind));
                });
            }

            var motor = MacroContract.ForBuilder("MotorStarter").Parameters;
            Assert.Equal(MacroParameterKind.Placeholder,
                motor.Single(p => p.Name == "kw").Kind);
            Assert.Equal(MacroParameterKind.ValueSet,
                motor.Single(p => p.Name == "control").Kind);
            Assert.Equal(MacroParameterKind.ValueSet,
                motor.Single(p => p.Name == "protection").Kind);
            Assert.All(motor.Where(p => p.Name != "structure"),
                p => Assert.True(p.IsOperationParameter));
            Assert.False(motor.Single(p => p.Name == "structure").IsOperationParameter);

            // Counts of drawn devices are fixed in the macro.
            Assert.Equal(MacroParameterKind.Fixed,
                MacroContract.ForBuilder("Distribution").Parameters
                    .Single(p => p.Name == "lines").Kind);
            Assert.Equal(MacroParameterKind.Fixed,
                MacroContract.ForBuilder("Terminals").Parameters
                    .Single(p => p.Name == "count").Kind);

            var selector = MacroContract.ForBuilder("Signalling").Parameters
                .Single(p => p.Name == "selector");
            Assert.Equal(new[] { 1 }, selector.AppliesToVariants.ToArray());
        }

        [Fact]
        public void ValidatorAcceptsCompleteFolder()
        {
            FakeAllContractFiles(_root);
            var report = MacroContractValidator.Validate(_root);
            Assert.True(report.DirectoryExists);
            Assert.True(report.IsComplete);
            Assert.Equal(5, report.PresentFiles.Count);
            Assert.Empty(report.MissingFiles);
            Assert.Empty(report.UnexpectedFiles);
            Assert.Empty(report.EmptyFiles);
        }

        [Fact]
        public void ValidatorFindsOlmecaSubfolderUnderMacrosRoot()
        {
            var subfolder = Path.Combine(_root, "Olmeca");
            FakeAllContractFiles(subfolder);
            var report = MacroContractValidator.Validate(_root);
            Assert.Equal(subfolder, report.CheckedDirectory);
            Assert.True(report.IsComplete);
        }

        [Fact]
        public void ValidatorReportsMissingAndUnexpected()
        {
            FakeMacro(_root, "MOTOR_STARTER.ema");
            FakeMacro(_root, "DISTRIBUTION.ema"); // wrong extension: .emp expected
            FakeMacro(_root, "EXTRA.ema");
            FakeMacro(_root, "notes.txt");        // not a macro: ignored
            var report = MacroContractValidator.Validate(_root);
            Assert.False(report.IsComplete);
            Assert.Equal(new[] { "MOTOR_STARTER.ema" }, report.PresentFiles.ToArray());
            Assert.Contains("DISTRIBUTION.emp", report.MissingFiles);
            Assert.Contains("PLC_IO.ema", report.MissingFiles);
            Assert.Contains("TERMINALS.ema", report.MissingFiles);
            Assert.Contains("SIGNALLING.ems", report.MissingFiles);
            Assert.Equal(new[] { "DISTRIBUTION.ema", "EXTRA.ema" },
                report.UnexpectedFiles.OrderBy(f => f).ToArray());
            Assert.Contains("MISSING", report.ToString());
        }

        [Fact]
        public void ValidatorMatchesFileNamesCaseInsensitively()
        {
            foreach (var file in MacroContract.Files())
                FakeMacro(_root, file.FileName.ToLowerInvariant());
            var report = MacroContractValidator.Validate(_root);
            Assert.True(report.IsComplete);
            Assert.Equal(5, report.PresentFiles.Count);
        }

        [Fact]
        public void ValidatorFlagsEmptyFilesAsIncomplete()
        {
            FakeAllContractFiles(_root);
            FakeMacro(_root, "PLC_IO.ema", "");
            var report = MacroContractValidator.Validate(_root);
            Assert.False(report.IsComplete);
            Assert.Equal(new[] { "PLC_IO.ema" }, report.EmptyFiles.ToArray());
            Assert.Empty(report.MissingFiles);
        }

        [Fact]
        public void ValidatorReportsMissingDirectoryWithoutThrowing()
        {
            var missing = Path.Combine(_root, "does-not-exist");
            var report = MacroContractValidator.Validate(missing);
            Assert.False(report.DirectoryExists);
            Assert.False(report.IsComplete);
            Assert.Equal(5, report.MissingFiles.Count);
        }

        [Fact]
        public void ValidatorRejectsEmptyPath()
        {
            Assert.Throws<ArgumentException>(() => MacroContractValidator.Validate(null));
            Assert.Throws<ArgumentException>(() => MacroContractValidator.Validate(""));
        }
    }
}
