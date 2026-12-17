using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Olmeca.Execution;

namespace Olmeca
{
    /// <summary>Why one macro file is, or is not, usable.</summary>
    public enum MacroFileStatus
    {
        /// <summary>The file exists where the catalog points.</summary>
        Present = 0,

        /// <summary>The catalog path resolved, but no file is there.</summary>
        Missing = 1,

        /// <summary>
        /// The path still contains an EPLAN variable such as $(MD_MACROS):
        /// the host did not resolve it, so presence cannot be checked.
        /// </summary>
        UnresolvedVariable = 2,

        /// <summary>The catalog has no entry for a builder the program uses.</summary>
        NoCatalogEntry = 3
    }

    /// <summary>One macro file a program (or the whole catalog) needs.</summary>
    public sealed class MacroFileCheck
    {
        internal MacroFileCheck()
        {
            Variants = new List<int>();
            Pages = new List<string>();
        }

        public string Builder { get; internal set; }

        /// <summary>Catalog path as written, e.g. "$(MD_MACROS)\Olmeca\MOTOR_STARTER.ema". Null when the catalog has no entry.</summary>
        public string CatalogPath { get; internal set; }

        /// <summary>Path after the host resolved EPLAN variables; same as CatalogPath when it did not.</summary>
        public string ResolvedPath { get; internal set; }

        public MacroFileStatus Status { get; internal set; }

        /// <summary>Macro variants the program asks for (empty in a whole-catalog check).</summary>
        public IList<int> Variants { get; private set; }

        /// <summary>Pages whose operations need this file (empty in a whole-catalog check).</summary>
        public IList<string> Pages { get; private set; }

        public bool Ok { get { return Status == MacroFileStatus.Present; } }
    }

    /// <summary>
    /// Result of a macro presence check, written for a person, not a log file:
    /// what is missing, where it was expected, and how to fix it.
    /// </summary>
    public sealed class PreflightReport
    {
        internal PreflightReport()
        {
            Files = new List<MacroFileCheck>();
        }

        public IList<MacroFileCheck> Files { get; private set; }

        public bool Ok
        {
            get
            {
                foreach (var file in Files)
                    if (!file.Ok) return false;
                return true;
            }
        }

        public int MissingCount
        {
            get
            {
                var n = 0;
                foreach (var file in Files)
                    if (!file.Ok) n++;
                return n;
            }
        }

        /// <summary>Plain-data form for hosts that answer with JSON.</summary>
        public Dictionary<string, object> ToDictionary()
        {
            var files = new List<object>();
            foreach (var file in Files)
                files.Add(new Dictionary<string, object>
                {
                    { "builder", file.Builder },
                    { "catalog_path", file.CatalogPath },
                    { "resolved_path", file.ResolvedPath },
                    { "status", file.Status.ToString() },
                    { "variants", new List<int>(file.Variants) },
                    { "pages", new List<string>(file.Pages) }
                });
            return new Dictionary<string, object>
            {
                { "ok", Ok },
                { "missing", MissingCount },
                { "files", files },
                { "message", ToText() }
            };
        }

        /// <summary>The message a desktop app shows verbatim when generation cannot start.</summary>
        public string ToText()
        {
            var sb = new StringBuilder();
            if (Ok)
            {
                sb.Append("All ").Append(Files.Count)
                  .Append(" macro file(s) Olmeca needs are present.").Append('\n');
                foreach (var file in Files)
                    sb.Append("  OK       ").Append(file.ResolvedPath)
                      .Append("  (").Append(file.Builder).Append(')').Append('\n');
                return sb.ToString();
            }

            sb.Append("Olmeca cannot generate yet: ").Append(MissingCount)
              .Append(" of ").Append(Files.Count)
              .Append(" macro file(s) are not usable. Nothing was written.").Append('\n');
            foreach (var file in Files)
            {
                switch (file.Status)
                {
                    case MacroFileStatus.Present:
                        sb.Append("  OK       ").Append(file.ResolvedPath)
                          .Append("  (").Append(file.Builder).Append(')').Append('\n');
                        break;
                    case MacroFileStatus.Missing:
                        sb.Append("  MISSING  ").Append(file.ResolvedPath)
                          .Append("  (").Append(file.Builder).Append(')').Append('\n');
                        break;
                    case MacroFileStatus.UnresolvedVariable:
                        sb.Append("  UNKNOWN  ").Append(file.CatalogPath)
                          .Append("  (").Append(file.Builder)
                          .Append("): the EPLAN path variable was not resolved, so the file cannot be checked.")
                          .Append('\n');
                        break;
                    case MacroFileStatus.NoCatalogEntry:
                        sb.Append("  NO ENTRY builder ").Append(file.Builder)
                          .Append(" has no macro in the catalog.").Append('\n');
                        break;
                }
            }
            sb.Append("Fix: install the Olmeca macro project so the files above exist " +
                      "(the default catalog expects them under $(MD_MACROS)\\Olmeca\\), " +
                      "or point the macro catalog at the folder where your macros live. " +
                      "Olmeca never downloads macros: generation works fully offline.")
              .Append('\n');
            return sb.ToString();
        }

        public override string ToString()
        {
            return ToText();
        }
    }

    /// <summary>
    /// Macro presence check for desktop hosts (Sprint 11, Bochica): before
    /// offering generation, and again before executing, verify that every
    /// macro file the catalog points at is really there. A missing macro is
    /// a plain-language explanation with the fix, never a stack trace from
    /// inside EPLAN halfway through an insertion.
    ///
    /// Strictly local: this only stats files through the injected predicate.
    /// It never fetches a catalog or a macro from the network, so it is safe
    /// under a strict-privacy offline mode.
    /// </summary>
    public static class MacroPreflight
    {
        /// <summary>The builders the default catalog covers, for a first-run check.</summary>
        public static readonly string[] KnownBuilders =
            { "Distribution", "MotorStarter", "PlcIo", "Terminals", "Signalling" };

        /// <summary>
        /// Checks the macro files one program needs (deduplicated: four motor
        /// outputs need MOTOR_STARTER.ema once, with their variants listed).
        /// </summary>
        /// <param name="resolvePath">
        /// Turns a catalog path into a real one, resolving EPLAN variables
        /// such as $(MD_MACROS). The host knows those folders; the core does
        /// not. Null leaves paths as written, and unresolved variables are
        /// reported instead of being stat'ed as literal folders.
        /// </param>
        /// <param name="fileExists">Defaults to File.Exists; injectable for tests.</param>
        public static PreflightReport CheckProject(Project project, MacroCatalog catalog = null,
            Func<string, string> resolvePath = null, Func<string, bool> fileExists = null)
        {
            if (project == null) throw new ArgumentNullException("project");
            catalog = catalog ?? MacroCatalog.Default();
            var report = new PreflightReport();
            // Deduplicated per file, not per builder: a catalog pattern with
            // {variant} makes each variant a different file to check.
            var byFile = new Dictionary<string, MacroFileCheck>(StringComparer.OrdinalIgnoreCase);

            foreach (var page in project.BuildPlan().Pages)
                foreach (var op in page.Operations)
                {
                    MacroCatalogEntry entry;
                    var key = catalog.TryGet(op.Builder, out entry)
                        ? entry.FileFor(op.Variant)
                        : "builder:" + op.Builder;
                    MacroFileCheck check;
                    if (!byFile.TryGetValue(key, out check))
                    {
                        check = CheckBuilder(op.Builder, op.Variant, catalog, resolvePath, fileExists);
                        byFile[key] = check;
                        report.Files.Add(check);
                    }
                    if (!check.Variants.Contains(op.Variant)) check.Variants.Add(op.Variant);
                    if (!check.Pages.Contains(page.Name)) check.Pages.Add(page.Name);
                }
            return report;
        }

        /// <summary>
        /// First-run check: every builder in the catalog contract, whether or
        /// not a program uses it yet. This is the "is the macro project
        /// installed?" question a desktop app asks before showing the feature.
        /// </summary>
        public static PreflightReport CheckCatalog(MacroCatalog catalog = null,
            Func<string, string> resolvePath = null, Func<string, bool> fileExists = null)
        {
            catalog = catalog ?? MacroCatalog.Default();
            var report = new PreflightReport();
            foreach (var builder in KnownBuilders)
                report.Files.Add(CheckBuilder(builder, 0, catalog, resolvePath, fileExists));
            return report;
        }

        private static MacroFileCheck CheckBuilder(string builder, int variant, MacroCatalog catalog,
            Func<string, string> resolvePath, Func<string, bool> fileExists)
        {
            var check = new MacroFileCheck { Builder = builder };
            MacroCatalogEntry entry;
            if (!catalog.TryGet(builder, out entry))
            {
                check.Status = MacroFileStatus.NoCatalogEntry;
                return check;
            }

            check.CatalogPath = entry.FileFor(variant);
            check.ResolvedPath = resolvePath != null
                ? resolvePath(check.CatalogPath)
                : check.CatalogPath;
            if (check.ResolvedPath == null || check.ResolvedPath.IndexOf("$(", StringComparison.Ordinal) >= 0)
            {
                check.Status = MacroFileStatus.UnresolvedVariable;
                return check;
            }
            var exists = fileExists ?? File.Exists;
            check.Status = exists(check.ResolvedPath)
                ? MacroFileStatus.Present
                : MacroFileStatus.Missing;
            return check;
        }
    }
}
