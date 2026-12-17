using System;
using Olmeca.Execution;

namespace Olmeca.Eplan2026
{
    /// <summary>2026 adapter facts, without touching the API.</summary>
    public static class Eplan2026Info
    {
        public const string EplanVersion = "2026";
        public const string Runtime = ".NET Framework 4.8 (eplan-mcp netfx script host)";

        // In 2026 the managed assemblies are Eplan.EplApi.*u.dll.
        // In 2027 they are *Netu.dll (see Olmeca.Eplan2027).
        public const string AssemblySuffix = "u.dll";
    }

#if EPLAN_2026_REAL
    // ------------------------------------------------------------------
    // Real adapter against EPLAN 2026. NOT VERIFIED LIVE: the dev
    // environment has no EPLAN and none of its DLLs. It only compiles with
    // EPLAN_2026_REAL defined and references to Eplan.EplApi.DataModelu.dll /
    // HEServicesu.dll from the EPLAN 2026 Bin. Signatures verified against the
    // scraped 2026 documentation (Api/Asm/Insert): WindowMacro(string, int,
    // Page, PointD, MoveKind) -> StorableObject[]; PageMacro(string, Page,
    // Project, bool); SymbolMacro(string, int, Page, PointD, MoveKind).
    // Page/structure resolution is supplied by the host
    // (the eplan-mcp script host), which already knows how to read the project.
    // ------------------------------------------------------------------
    using Eplan.EplApi.Base;      // PointD
    using Eplan.EplApi.DataModel; // Project, Page
    using Eplan.EplApi.HEServices; // Insert

    public sealed class Eplan2026Host : IEplanMacroHost
    {
        private readonly Project _project;
        private readonly Func<string, Page> _pageByName;
        private readonly Func<string, bool> _structureExists;
        private readonly Insert _insert = new Insert();

        public Eplan2026Host(Project project, Func<string, Page> pageByName,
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
