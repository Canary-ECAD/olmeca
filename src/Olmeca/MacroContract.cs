using System;
using System.Collections.Generic;
using System.IO;

namespace Olmeca.Execution
{
    /// <summary>
    /// How a builder parameter is meant to reach an inserted macro.
    /// This is a classification of intent for the macro author
    /// (Sprint 7); it is NOT implemented assignment: today
    /// <see cref="IEplanMacroHost"/> has no placeholder/value-set API
    /// and <see cref="MacroPlanExecutor"/> passes only file, variant,
    /// page and insertion point to the host. Until Sprint 8 proves
    /// what EPLAN accepts on insert, every parameter below is, in
    /// practice, whatever the macro was drawn with.
    /// </summary>
    public enum MacroParameterKind
    {
        /// <summary>
        /// A per-insertion value substituted into a placeholder
        /// object variable: a tag, a rating/setting text, a function
        /// text. Geometry does not change.
        /// </summary>
        Placeholder = 0,

        /// <summary>
        /// A choice among predefined configurations. In EPLAN this
        /// maps to placeholder value sets where possible; where the
        /// choice changes the device set (protection, control, card
        /// kind) a value set alone may not add/remove geometry, and
        /// Sprint 8 must decide between value sets, extra variants
        /// or separate macros. Recorded here so the decision is
        /// explicit, not accidental.
        /// </summary>
        ValueSet = 1,

        /// <summary>
        /// Fixed in the macro as drawn. The builder may emit the
        /// parameter, but changing it in the program does not change
        /// the inserted macro; changing it means redrawing the macro
        /// or adding a variant. Counts of drawn devices (lines,
        /// terminals, channels) are fixed for this reason.
        /// </summary>
        Fixed = 2
    }

    /// <summary>One parameter of one builder operation, classified.</summary>
    public sealed class MacroParameterContract
    {
        public MacroParameterContract(string name, MacroParameterKind kind,
            string description, bool isOperationParameter, params int[] appliesToVariants)
        {
            Name = name;
            Kind = kind;
            Description = description;
            IsOperationParameter = isOperationParameter;
            AppliesToVariants = appliesToVariants ?? new int[0];
        }

        /// <summary>
        /// Parameter name. For operation parameters this is exactly
        /// the key in <see cref="OperationPlan.Parameters"/>; for the
        /// rest it names a builder argument or device property that
        /// the operation does not currently carry (a known gap).
        /// </summary>
        public string Name { get; private set; }
        public MacroParameterKind Kind { get; private set; }
        public string Description { get; private set; }

        /// <summary>True if the builder puts it in OperationPlan.Parameters today.</summary>
        public bool IsOperationParameter { get; private set; }

        /// <summary>Variant indices it applies to; empty means all variants.</summary>
        public IList<int> AppliesToVariants { get; private set; }
    }

    /// <summary>
    /// One device a macro variant is expected to contain, derived
    /// from what the builder puts in the plan. Tag patterns use
    /// {n}, {i}, {card}, {strip}, {selector} and {address}
    /// placeholders for the per-insertion values.
    /// </summary>
    public sealed class MacroDeviceContract
    {
        public MacroDeviceContract(string tagPattern, string kind, bool optional, string note)
        {
            TagPattern = tagPattern;
            Kind = kind;
            Optional = optional;
            Note = note;
        }

        public string TagPattern { get; private set; }

        /// <summary>Device kind exactly as the builder emits it (DevicePlan.Kind).</summary>
        public string Kind { get; private set; }

        /// <summary>
        /// True when the device depends on a builder argument that
        /// the variant index does not encode (protection/control
        /// choice, a boolean, a count). Optional devices are
        /// alternatives or conditionals; see <see cref="Note"/>.
        /// </summary>
        public bool Optional { get; private set; }
        public string Note { get; private set; }
    }

    /// <summary>One variant of one contract macro file.</summary>
    public sealed class MacroVariantContract
    {
        public MacroVariantContract(int variant, string name, string description,
            IList<MacroDeviceContract> devices)
        {
            Variant = variant;
            Name = name;
            Description = description;
            Devices = devices;
        }

        /// <summary>0-based variant index, as emitted in OperationPlan.Variant.</summary>
        public int Variant { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        public IList<MacroDeviceContract> Devices { get; private set; }
    }

    /// <summary>One of the five macro files of the contract.</summary>
    public sealed class MacroFileContract
    {
        public MacroFileContract(string builder, OperationKind kind, string fileName,
            IList<MacroVariantContract> variants, IList<MacroParameterContract> parameters)
        {
            Builder = builder;
            Kind = kind;
            FileName = fileName;
            Variants = variants;
            Parameters = parameters;
        }

        /// <summary>Builder name as emitted in OperationPlan.Builder.</summary>
        public string Builder { get; private set; }
        public OperationKind Kind { get; private set; }

        /// <summary>File name only, e.g. "MOTOR_STARTER.ema".</summary>
        public string FileName { get; private set; }

        /// <summary>Path relative to $(MD_MACROS), e.g. @"Olmeca\MOTOR_STARTER.ema".</summary>
        public string RelativePath { get { return @"Olmeca\" + FileName; } }

        /// <summary>Catalog path, e.g. @"$(MD_MACROS)\Olmeca\MOTOR_STARTER.ema".</summary>
        public string CatalogPath { get { return @"$(MD_MACROS)\" + RelativePath; } }

        public IList<MacroVariantContract> Variants { get; private set; }
        public IList<MacroParameterContract> Parameters { get; private set; }

        public MacroVariantContract Variant(int variant)
        {
            foreach (var v in Variants)
                if (v.Variant == variant) return v;
            return null;
        }
    }

    /// <summary>
    /// The versioned macro contract (Sprint 7): the five files the
    /// default <see cref="MacroCatalog"/> points at, their variants,
    /// the device set each variant must contain (derived from the
    /// builders in Page.cs / Builders.cs) and every builder
    /// parameter classified placeholder / value-set / fixed.
    ///
    /// Honest status: these macro files do not exist yet. This
    /// manifest is the contract they must be authored against in
    /// EPLAN 2026 (see docs/MACROS.md); nothing here claims a macro
    /// exists, contains these devices, or has been inserted.
    /// Variant semantics are the ones the builders already emit:
    /// Distribution 0 plain / 1 with power meter, MotorStarter =
    /// StartKind index (0 Direct, 1 Reversing, 2 StarDelta, 3 Vfd),
    /// PlcIo 0, Terminals 0, Signalling 0 lamps / 1 selector
    /// (SelectorMan0Auto emits builder "Signalling", variant 1).
    ///
    /// Known gaps the contract exposes rather than hides:
    /// - Insert.PageMacro takes no variant, so Distribution 0/1 is
    ///   recorded in the plan but never reaches EPLAN today.
    /// - No placeholder/value-set assignment exists in the host
    ///   interface, so no parameter reaches the macro on insert.
    /// - Only MotorStarter operations carry a Structure, so
    ///   idempotent skip covers motors only.
    /// Bump <see cref="ContractVersion"/> whenever a file name,
    /// variant index, device set or parameter classification
    /// changes, and record the change in ROADMAP.md.
    /// </summary>
    public static class MacroContract
    {
        /// <summary>Contract version. 1 = the Sprint 7 contract as first written.</summary>
        public const int ContractVersion = 1;

        /// <summary>Folder under $(MD_MACROS) the five files live in.</summary>
        public const string FolderName = "Olmeca";

        private static MacroDeviceContract Dev(string tag, string kind)
        {
            return new MacroDeviceContract(tag, kind, false, null);
        }

        private static MacroDeviceContract Opt(string tag, string kind, string note)
        {
            return new MacroDeviceContract(tag, kind, true, note);
        }

        private static MacroParameterContract Param(string name, MacroParameterKind kind,
            string description, params int[] variants)
        {
            return new MacroParameterContract(name, kind, description, true, variants);
        }

        private static MacroParameterContract Gap(string name, MacroParameterKind kind,
            string description, params int[] variants)
        {
            // Not in OperationPlan.Parameters today: builder argument
            // or device property only. The macro author still needs
            // to know about it, and Sprint 8 must decide how (or
            // whether) it reaches the macro.
            return new MacroParameterContract(name, kind, description, false, variants);
        }

        /// <summary>The five contract files, in catalog order.</summary>
        public static IList<MacroFileContract> Files()
        {
            return new List<MacroFileContract>
            {
                Distribution(), MotorStarter(), PlcIo(), Terminals(), Signalling()
            };
        }

        public static MacroFileContract ForBuilder(string builder)
        {
            foreach (var file in Files())
                if (string.Equals(file.Builder, builder, StringComparison.OrdinalIgnoreCase))
                    return file;
            return null;
        }

        private static MacroFileContract Distribution()
        {
            var plain = new List<MacroDeviceContract>
            {
                Dev("-Q0", "main_breaker"),
                Dev("-Q{i}", "line_breaker"),   // i = 1..lines
                Dev("-X0", "earth_bar")
            };
            var withMeter = new List<MacroDeviceContract>
            {
                Dev("-Q0", "main_breaker"),
                Dev("-P1", "power_meter"),
                Dev("-Q{i}", "line_breaker"),   // i = 1..lines
                Dev("-X0", "earth_bar")
            };
            return new MacroFileContract("Distribution", OperationKind.InsertPageMacro,
                "DISTRIBUTION.emp",
                new List<MacroVariantContract>
                {
                    new MacroVariantContract(0, "Plain",
                        "Incomer and protected outgoing lines, no power meter " +
                        "(Distribution(powerMeter: false)). NOTE: Insert.PageMacro " +
                        "takes no variant index, so today EPLAN cannot be told to " +
                        "pick this variant; see docs/MACROS.md.", plain),
                    new MacroVariantContract(1, "WithPowerMeter",
                        "As variant 0 plus power meter -P1 " +
                        "(Distribution(powerMeter: true)). Same PageMacro " +
                        "variant gap as variant 0.", withMeter)
                },
                new List<MacroParameterContract>
                {
                    Param("amps", MacroParameterKind.Placeholder,
                        "Incomer rating in A; placeholder text on -Q0 and on each " +
                        "line breaker -Q{i} (builder sets the same value on both)."),
                    Param("lines", MacroParameterKind.Fixed,
                        "Number of protected outgoing lines -Q1..-Qn. A count of " +
                        "drawn devices: fixed by how the page macro is drawn. " +
                        "Changing it needs a redrawn macro or extra variants; " +
                        "the emitted parameter alone changes nothing on insert."),
                    Gap("powerMeter", MacroParameterKind.ValueSet,
                        "Selects variant 1 over variant 0 in the plan. Not an " +
                        "operation parameter and, because PageMacro has no " +
                        "variant argument, not delivered to EPLAN today.")
                });
        }

        private static List<MacroDeviceContract> MotorBase()
        {
            // Protection and control are builder arguments the variant
            // index does not encode, so their devices are alternatives.
            return new List<MacroDeviceContract>
            {
                Opt("=MOTOR{n}-Q1", "motor_breaker",
                    "ProtectionKind.MotorBreaker only (alternative to -F1/-F2)."),
                Opt("=MOTOR{n}-F1", "fuses",
                    "ProtectionKind.FusesAndThermal only (alternative to -Q1)."),
                Opt("=MOTOR{n}-F2", "thermal_relay",
                    "ProtectionKind.FusesAndThermal only (alternative to -Q1)."),
                Dev("=MOTOR{n}-X1", "terminal_strip"),
                Dev("+FLD-M{n}", "motor"),
                Opt("=MOTOR{n}-DO", "plc_do",
                    "ControlKind.Plc only: run output, function text \"Motor {n} run\"."),
                Opt("=MOTOR{n}-DI", "plc_di",
                    "ControlKind.Plc only: fault input, function text \"Motor {n} fault\"."),
                Opt("=MOTOR{n}-S1", "pushbutton_start",
                    "ControlKind.Pushbuttons only (start). Under SelectorMan0Auto " +
                    "-S1 is the selector instead; see next entries."),
                Opt("=MOTOR{n}-S1", "selector_man_0_auto",
                    "ControlKind.SelectorMan0Auto only (selector)."),
                Opt("=MOTOR{n}-S2", "pushbutton_start",
                    "ControlKind.SelectorMan0Auto only (start)."),
                Opt("=MOTOR{n}-S0", "pushbutton_stop",
                    "ControlKind.Pushbuttons or SelectorMan0Auto (stop).")
            };
        }

        private static List<MacroDeviceContract> MotorVariant(
            params MacroDeviceContract[] startDevices)
        {
            var devices = new List<MacroDeviceContract>(startDevices);
            devices.AddRange(MotorBase());
            return devices;
        }

        private static MacroFileContract MotorStarter()
        {
            return new MacroFileContract("MotorStarter", OperationKind.InsertWindowMacro,
                "MOTOR_STARTER.ema",
                new List<MacroVariantContract>
                {
                    new MacroVariantContract(0, "Direct",
                        "Direct-on-line start (StartKind.Direct): one contactor.",
                        MotorVariant(Dev("=MOTOR{n}-KM1", "contactor"))),
                    new MacroVariantContract(1, "Reversing",
                        "Reversing start (StartKind.Reversing): two contactors.",
                        MotorVariant(
                            Dev("=MOTOR{n}-KM1", "contactor"),
                            Dev("=MOTOR{n}-KM2", "contactor"))),
                    new MacroVariantContract(2, "StarDelta",
                        "Star-delta start (StartKind.StarDelta): line/star/delta " +
                        "contactors plus timer.",
                        MotorVariant(
                            Dev("=MOTOR{n}-KM1", "contactor"),  // line
                            Dev("=MOTOR{n}-KM2", "contactor"),  // star
                            Dev("=MOTOR{n}-KM3", "contactor"),  // delta
                            Dev("=MOTOR{n}-KT1", "timer"))),
                    new MacroVariantContract(3, "Vfd",
                        "Variable-frequency drive (StartKind.Vfd): drive, no contactor.",
                        MotorVariant(Dev("=MOTOR{n}-U1", "vfd")))
                },
                new List<MacroParameterContract>
                {
                    Param("kw", MacroParameterKind.Placeholder,
                        "Motor power in kW; placeholder text on contactor(s), " +
                        "drive (variant 3) and motor +FLD-M{n}."),
                    Param("amps", MacroParameterKind.Placeholder,
                        "Motor rated current / protection setting in A; " +
                        "placeholder text on -Q1 or -F2 and on the motor."),
                    Param("control", MacroParameterKind.ValueSet,
                        "ControlKind.Plc / Pushbuttons / SelectorMan0Auto. " +
                        "Changes the control device set inside every variant; " +
                        "value set, extra variants or separate control macro " +
                        "is a Sprint 7/8 decision."),
                    Param("protection", MacroParameterKind.ValueSet,
                        "ProtectionKind.MotorBreaker / FusesAndThermal. " +
                        "Changes -Q1 versus -F1+-F2 inside every variant; " +
                        "same decision as control."),
                    Param("cable_mm2", MacroParameterKind.Placeholder,
                        "Motor cable cross-section in mm2; placeholder text " +
                        "on the motor/cable (builder defaults it from amps)."),
                    Gap("structure", MacroParameterKind.Placeholder,
                        "Operation structure =MOTOR{n}+CAB and every =MOTOR{n} " +
                        "tag. Carried on the operation, not in Parameters, " +
                        "and not passed to the insert call today: tags must " +
                        "come from macro placeholders or Sprint 8 wiring.")
                });
        }

        private static MacroFileContract PlcIo()
        {
            return new MacroFileContract("PlcIo", OperationKind.InsertWindowMacro,
                "PLC_IO.ema",
                new List<MacroVariantContract>
                {
                    new MacroVariantContract(0, "Card",
                        "One PLC I/O card with its channels, wired to the " +
                        "-XPLC strip. DI/DO is not a variant: it follows " +
                        "from the card kind and the signal addresses.",
                        new List<MacroDeviceContract>
                        {
                            Dev("{card}", "plc_di16 / plc_do16 (kind as passed)"),
                            Dev("{card}:{address}", "plc_channel"),
                            Dev("-XPLC", "terminal_strip")
                        })
                },
                new List<MacroParameterContract>
                {
                    Param("card", MacroParameterKind.Placeholder,
                        "Card tag, e.g. -A2; placeholder for the card and " +
                        "channel device tags."),
                    Param("kind", MacroParameterKind.ValueSet,
                        "Card kind, e.g. plc_di16 / plc_do16. Selects the " +
                        "card symbol/article; value set or extra variants " +
                        "per card type is a Sprint 7/8 decision."),
                    Gap("signals", MacroParameterKind.Placeholder,
                        "Per-channel address (I0.0, Q1.3...) and function " +
                        "text. Device properties in the plan, not operation " +
                        "parameters; placeholder text per channel."),
                    Gap("signal count", MacroParameterKind.Fixed,
                        "Number of channels drawn in the macro (e.g. 16). " +
                        "The builder lists only the used signals; unused " +
                        "drawn channels are the macro author's call.")
                });
        }

        private static MacroFileContract Terminals()
        {
            return new MacroFileContract("Terminals", OperationKind.InsertWindowMacro,
                "TERMINALS.ema",
                new List<MacroVariantContract>
                {
                    new MacroVariantContract(0, "Strip",
                        "One numbered field terminal strip.",
                        new List<MacroDeviceContract>
                        {
                            Dev("{strip}", "terminal_strip"),
                            Dev("{strip}:{number}", "terminal")
                        })
                },
                new List<MacroParameterContract>
                {
                    Param("strip", MacroParameterKind.Placeholder,
                        "Strip tag, e.g. -X1; placeholder for strip and " +
                        "terminal device tags."),
                    Param("count", MacroParameterKind.Fixed,
                        "Number of terminals. A count of drawn devices: " +
                        "fixed by how the window macro is drawn (draw the " +
                        "largest strip needed, or add variants per count)."),
                    Gap("cable_mm2", MacroParameterKind.Placeholder,
                        "Terminal cross-section in mm2. A device property " +
                        "in the plan, not an operation parameter today."),
                    Gap("start", MacroParameterKind.Placeholder,
                        "First terminal number (builder argument, default 1). " +
                        "Not an operation parameter today; numbering offset " +
                        "must come from a placeholder or be fixed at 1.")
                });
        }

        private static MacroFileContract Signalling()
        {
            return new MacroFileContract("Signalling", OperationKind.InsertSymbolMacro,
                "SIGNALLING.ems",
                new List<MacroVariantContract>
                {
                    new MacroVariantContract(0, "Lamps",
                        "Door signalling lamps on +24V (Signalling()).",
                        new List<MacroDeviceContract>
                        {
                            Dev("-H0", "lamp_power"),
                            Dev("-H1", "lamp_running"),
                            Dev("-H2", "lamp_fault"),
                            Dev("-XPLC", "terminal_strip")
                        }),
                    new MacroVariantContract(1, "SelectorMan0Auto",
                        "MAN-0-AUTO selector with start/stop pushbuttons " +
                        "and emergency stop (SelectorMan0Auto() emits " +
                        "builder \"Signalling\", variant 1).",
                        new List<MacroDeviceContract>
                        {
                            Dev("{selector}", "selector_man_0_auto"),
                            Dev("-S2", "pushbutton_start"),
                            Dev("-S0", "pushbutton_stop"),
                            Opt("-S9", "emergency_stop",
                                "Only when SelectorMan0Auto(emergencyStop: true), " +
                                "the default; the variant cannot omit it."),
                            Dev("-XPLC", "terminal_strip")
                        })
                },
                new List<MacroParameterContract>
                {
                    Param("selector", MacroParameterKind.Placeholder,
                        "Selector tag, default -S1; placeholder for the " +
                        "selector device tag.", 1),
                    Gap("running/fault/power", MacroParameterKind.Fixed,
                        "Which lamps exist. Builder booleans, not operation " +
                        "parameters; variant 0 is drawn with all three lamps " +
                        "and omitting one is not supported by the contract.", 0),
                    Gap("emergencyStop", MacroParameterKind.Fixed,
                        "Whether -S9 exists. Builder boolean, not an " +
                        "operation parameter; variant 1 is drawn with the " +
                        "emergency stop and cannot omit it.", 1)
                });
        }
    }

    /// <summary>Result of checking a macro folder against the contract.</summary>
    public sealed class MacroContractValidationReport
    {
        internal MacroContractValidationReport(string rootDirectory, string checkedDirectory,
            bool directoryExists, IList<string> presentFiles, IList<string> missingFiles,
            IList<string> unexpectedFiles, IList<string> emptyFiles)
        {
            RootDirectory = rootDirectory;
            CheckedDirectory = checkedDirectory;
            DirectoryExists = directoryExists;
            PresentFiles = presentFiles;
            MissingFiles = missingFiles;
            UnexpectedFiles = unexpectedFiles;
            EmptyFiles = emptyFiles;
        }

        /// <summary>Directory the caller passed in.</summary>
        public string RootDirectory { get; private set; }

        /// <summary>
        /// Directory actually checked: RootDirectory\Olmeca when that
        /// subfolder exists, otherwise RootDirectory itself.
        /// </summary>
        public string CheckedDirectory { get; private set; }
        public bool DirectoryExists { get; private set; }

        /// <summary>Contract files found (file names as in the contract).</summary>
        public IList<string> PresentFiles { get; private set; }

        /// <summary>Contract files not found.</summary>
        public IList<string> MissingFiles { get; private set; }

        /// <summary>
        /// Macro files (.ema/.emp/.ems/.emc) present but not in the
        /// contract, including a contract stem with the wrong
        /// extension. Non-macro files are ignored.
        /// </summary>
        public IList<string> UnexpectedFiles { get; private set; }

        /// <summary>Contract files present but zero bytes: not real macros.</summary>
        public IList<string> EmptyFiles { get; private set; }

        /// <summary>
        /// True only when every contract file is present and
        /// non-empty. Unexpected files do not break completeness;
        /// they are reported so the folder can be cleaned up.
        /// This says nothing about variants or contents: those can
        /// only be checked in EPLAN (docs/MACROS.md checklist).
        /// </summary>
        public bool IsComplete
        {
            get { return DirectoryExists && MissingFiles.Count == 0 && EmptyFiles.Count == 0; }
        }

        public override string ToString()
        {
            var lines = new List<string>();
            lines.Add("Macro contract v" + MacroContract.ContractVersion +
                      " check of " + CheckedDirectory);
            if (!DirectoryExists)
                lines.Add("  directory does not exist");
            foreach (var f in PresentFiles) lines.Add("  present:    " + f);
            foreach (var f in MissingFiles) lines.Add("  MISSING:    " + f);
            foreach (var f in EmptyFiles) lines.Add("  EMPTY:      " + f + " (0 bytes, not a macro)");
            foreach (var f in UnexpectedFiles) lines.Add("  unexpected: " + f);
            lines.Add(IsComplete
                ? "  complete: all contract files present (variants/contents not checked; that needs EPLAN)"
                : "  INCOMPLETE: see MISSING/EMPTY above");
            return string.Join(Environment.NewLine, lines.ToArray());
        }
    }

    /// <summary>
    /// Checks a macro folder against <see cref="MacroContract"/>
    /// without EPLAN: which contract files are missing, empty or
    /// unexpected. File names are matched case-insensitively
    /// (Windows). Variants and macro contents cannot be verified
    /// from the file system and are explicitly out of scope.
    /// </summary>
    public static class MacroContractValidator
    {
        private static readonly string[] MacroExtensions = { ".ema", ".emp", ".ems", ".emc" };

        /// <summary>
        /// Validates <paramref name="rootDirectory"/>, which may be
        /// either the macros root (containing an Olmeca subfolder,
        /// i.e. what $(MD_MACROS) points at) or the Olmeca folder
        /// itself. A non-existent directory is reported, not thrown.
        /// </summary>
        public static MacroContractValidationReport Validate(string rootDirectory)
        {
            if (string.IsNullOrEmpty(rootDirectory))
                throw new ArgumentException("A macro root directory is required.", "rootDirectory");

            var subfolder = Path.Combine(rootDirectory, MacroContract.FolderName);
            var checkedDirectory = Directory.Exists(subfolder) ? subfolder : rootDirectory;
            var exists = Directory.Exists(checkedDirectory);

            var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in MacroContract.Files())
                expected[file.FileName] = file.FileName;

            var present = new List<string>();
            var unexpected = new List<string>();
            var empty = new List<string>();

            if (exists)
            {
                foreach (var path in Directory.GetFiles(checkedDirectory))
                {
                    var name = Path.GetFileName(path);
                    string contractName;
                    if (expected.TryGetValue(name, out contractName))
                    {
                        if (!present.Contains(contractName)) present.Add(contractName);
                        if (new FileInfo(path).Length == 0 && !empty.Contains(contractName))
                            empty.Add(contractName);
                    }
                    else if (IsMacroFile(name))
                    {
                        unexpected.Add(name);
                    }
                }
            }

            var missing = new List<string>();
            foreach (var file in MacroContract.Files())
                if (!present.Contains(file.FileName)) missing.Add(file.FileName);

            present.Sort(StringComparer.OrdinalIgnoreCase);
            missing.Sort(StringComparer.OrdinalIgnoreCase);
            unexpected.Sort(StringComparer.OrdinalIgnoreCase);
            empty.Sort(StringComparer.OrdinalIgnoreCase);

            return new MacroContractValidationReport(rootDirectory, checkedDirectory,
                exists, present, missing, unexpected, empty);
        }

        private static bool IsMacroFile(string fileName)
        {
            foreach (var ext in MacroExtensions)
                if (fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
