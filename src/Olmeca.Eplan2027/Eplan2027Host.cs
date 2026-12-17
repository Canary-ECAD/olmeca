using System;
using Olmeca.Execution;

namespace Olmeca.Eplan2027
{
    /// <summary>
    /// EPLAN 2027 adapter. What changes versus 2026 (stable):
    /// - Runtime: .NET 8 instead of .NET Framework 4.8. The eplan-mcp script
    ///   host already distinguishes net8 (2027+) from netfx (2026).
    /// - Managed assemblies: Eplan.EplApi.*Netu.dll instead of *u.dll.
    ///   The 2027 *u.dll files are native twins: never reference them.
    /// - The surface Olmeca uses (HEServices.Insert.WindowMacro /
    ///   PageMacro / SymbolMacro, DataModel.Project/Page, Base.PointD)
    ///   is the same; that is why the core and the executor are shared as
    ///   they are and this project only supplies the host.
    ///
    /// NOT VERIFIED LIVE: no EPLAN 2027 in the development environment.
    /// The real host below compiles only with EPLAN_2027_REAL defined and
    /// references to the *Netu.dll files from the EPLAN 2027 Bin, just like
    /// 2026 with EPLAN_2026_REAL. Without the symbol this project builds
    /// anywhere and the adapter reuses the core executors and catalogs
    /// against any host. Validation procedure: docs/EPLAN2027.md.
    /// </summary>
    public static class Eplan2027Info
    {
        public const string EplanVersion = "2027";
        public const string Runtime = ".NET 8 (eplan-mcp net8 script host)";
        public const string AssemblySuffix = "Netu.dll";

        /// <summary>Macro executor ready for a 2027 host (real or in-memory).</summary>
        public static MacroPlanExecutor CreateExecutor(MacroCatalog catalog = null)
        {
            return new MacroPlanExecutor(catalog);
        }

        /// <summary>Symbol-by-symbol executor ready for a 2027 symbol host.
        /// No real ISymbolHost exists yet, for 2026 or 2027: that is behind
        /// the real-EPLAN gate (ROADMAP Sprint 12).</summary>
        public static SymbolPlanExecutor CreateSymbolExecutor(SymbolCatalog catalog = null)
        {
            return new SymbolPlanExecutor(catalog);
        }
    }

#if EPLAN_2027_REAL
    // ------------------------------------------------------------------
    // Real adapter against EPLAN 2027. NOT VERIFIED LIVE: the dev
    // environment has no EPLAN and none of its DLLs, and nothing here has
    // run against a real 2027 install. It only compiles with
    // EPLAN_2027_REAL defined and references to the managed
    // Eplan.EplApi.DataModelNetu.dll / HEServicesNetu.dll (and BaseNetu)
    // from the EPLAN 2027 Bin — never the native *u.dll twins. Confirm the
    // exact assembly file names in the Bin at validation time; the suffix
    // rule is the contract, the file list is not yet verified.
    //
    // This mirrors Eplan2026Host member for member, on purpose: the Insert
    // signatures are the ones verified against the scraped 2026
    // documentation (Api/Asm/Insert) — WindowMacro(string, int, Page,
    // PointD, MoveKind) -> StorableObject[]; PageMacro(string, Page,
    // Project, bool); SymbolMacro(string, int, Page, PointD, MoveKind) —
    // assumed unchanged in 2027 until live validation says otherwise. Any
    // difference found there is recorded in docs/EPLAN2027.md and the
    // roadmap, not silently absorbed. Page/structure resolution is
    // supplied by the host application (the eplan-mcp net8 script host),
    // which already knows how to read the project.
    // ------------------------------------------------------------------
    using Eplan.EplApi.Base;      // PointD
    using Eplan.EplApi.DataModel; // Project, Page
    using Eplan.EplApi.HEServices; // Insert

    public sealed class Eplan2027Host : IEplanMacroHost
    {
        private readonly Project _project;
        private readonly Func<string, Page> _pageByName;
        private readonly Func<string, bool> _structureExists;
        private readonly Insert _insert = new Insert();

        public Eplan2027Host(Project project, Func<string, Page> pageByName,
            Func<string, bool> structureExists)
        {
            _project = project;
            _pageByName = pageByName;
            _structureExists = structureExists;
        }

        public bool PageExists(string pageName)
        {
            return _pageByName(pageName) != null;
        }

        public void EnsurePage(string pageName, PageRole role)
        {
            if (_pageByName(pageName) == null)
                throw new InvalidOperationException(
                    "Page " + pageName + " does not exist; create it first or " +
                    "supply a resolver that creates it. Olmeca does not invent " +
                    "sheet formats or title blocks: those belong to the user.");
        }

        public bool StructureExists(string structure)
        {
            return _structureExists(structure);
        }

        public void InsertWindowMacro(string file, int variant, string pageName, double xMm, double yMm)
        {
            _insert.WindowMacro(file, variant, RequirePage(pageName),
                new PointD(xMm, yMm), Insert.MoveKind.Absolute);
        }

        public void InsertPageMacro(string file, string insertAfterPageName)
        {
            var after = insertAfterPageName == null ? null : _pageByName(insertAfterPageName);
            _insert.PageMacro(file, after, _project, false);
        }

        public void InsertSymbolMacro(string file, int variant, string pageName, double xMm, double yMm)
        {
            _insert.SymbolMacro(file, variant, RequirePage(pageName),
                new PointD(xMm, yMm), Insert.MoveKind.Absolute);
        }

        private Page RequirePage(string pageName)
        {
            var page = _pageByName(pageName);
            if (page == null)
                throw new InvalidOperationException("Page not found: " + pageName);
            return page;
        }
    }
#endif
}
