using System;
using Olmeca.Execution;

namespace Olmeca.Eplan2026
{
    /// <summary>Datos del adaptador 2026, sin tocar la API.</summary>
    public static class Eplan2026Info
    {
        public const string EplanVersion = "2026";
        public const string Runtime = ".NET Framework 4.8 (script host netfx de eplan-mcp)";

        // En 2026 los ensamblados gestionados son Eplan.EplApi.*u.dll.
        // En 2027 son *Netu.dll (ver Olmeca.Eplan2027).
        public const string AssemblySuffix = "u.dll";
    }

#if EPLAN_2026_REAL
    // ------------------------------------------------------------------
    // Adaptador real contra EPLAN 2026. NO VERIFICADO EN VIVO: en el pod
    // no hay EPLAN ni sus DLL. Solo compila definiendo EPLAN_2026_REAL y
    // referenciando Eplan.EplApi.DataModelu.dll / HEServicesu.dll del
    // Bin de EPLAN 2026. Firmas verificadas en la documentación 2026
    // scrapeada (Api/Asm/Insert): WindowMacro(string, int, Page, PointD,
    // MoveKind) -> StorableObject[]; PageMacro(string, Page, Project,
    // bool); SymbolMacro(string, int, Page, PointD, MoveKind).
    // La resolución de páginas/estructuras la aporta el anfitrión
    // (script host de eplan-mcp), que ya sabe leer el proyecto.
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
                    "La página " + pageName + " no existe; créala antes o " +
                    "aporta un resolvedor que la cree. Olmeca no inventa " +
                    "formatos de hoja ni cajetines: son del usuario.");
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
                throw new InvalidOperationException("Página no encontrada: " + pageName);
            return page;
        }
    }
#endif
}
