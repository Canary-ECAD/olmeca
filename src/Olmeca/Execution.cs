using System;
using System.Collections.Generic;

namespace Olmeca.Execution
{
    /// <summary>Entrada del catálogo: qué macro toca a un builder.</summary>
    public sealed class MacroCatalogEntry
    {
        public MacroCatalogEntry(string builder, OperationKind kind, string filePattern)
        {
            Builder = builder;
            Kind = kind;
            FilePattern = filePattern;
        }

        public string Builder { get; private set; }
        public OperationKind Kind { get; private set; }

        /// <summary>Ruta con {variant} sustituible, p. ej. "$(MD_MACROS)\Olmeca\MOTOR_STARTER.ema".</summary>
        public string FilePattern { get; private set; }

        public string FileFor(int variant)
        {
            return FilePattern.Replace("{variant}", variant.ToString());
        }
    }

    /// <summary>
    /// Catálogo mínimo builder → macro. Sin catálogo no hay builder:
    /// los nombres de archivo son el contrato con el proyecto de macros
    /// del usuario; se pueden sustituir por los suyos.
    /// </summary>
    public sealed class MacroCatalog
    {
        private readonly Dictionary<string, MacroCatalogEntry> _entries =
            new Dictionary<string, MacroCatalogEntry>(StringComparer.OrdinalIgnoreCase);

        public MacroCatalog Add(string builder, OperationKind kind, string filePattern)
        {
            _entries[builder] = new MacroCatalogEntry(builder, kind, filePattern);
            return this;
        }

        public bool TryGet(string builder, out MacroCatalogEntry entry)
        {
            return _entries.TryGetValue(builder, out entry);
        }

        public static MacroCatalog Default()
        {
            return new MacroCatalog()
                .Add("Distribution", OperationKind.InsertPageMacro,
                     @"$(MD_MACROS)\Olmeca\DISTRIBUTION.emp")
                .Add("MotorStarter", OperationKind.InsertWindowMacro,
                     @"$(MD_MACROS)\Olmeca\MOTOR_STARTER.ema")
                .Add("PlcIo", OperationKind.InsertWindowMacro,
                     @"$(MD_MACROS)\Olmeca\PLC_IO.ema")
                .Add("Terminals", OperationKind.InsertWindowMacro,
                     @"$(MD_MACROS)\Olmeca\TERMINALS.ema")
                .Add("Signalling", OperationKind.InsertSymbolMacro,
                     @"$(MD_MACROS)\Olmeca\SIGNALLING.ems");
        }
    }

    /// <summary>
    /// Lo que un backend necesita del anfitrión EPLAN. El adaptador real
    /// (Olmeca.Eplan2026) lo implementa con HEServices.Insert; los tests
    /// usan <see cref="InMemoryMacroHost"/>. Firmas verificadas en la
    /// documentación 2026: Insert.WindowMacro(string, int, Page, PointD,
    /// MoveKind), Insert.PageMacro(string, Page, Project, bool),
    /// Insert.SymbolMacro(string, int, Page, PointD, MoveKind).
    /// </summary>
    public interface IEplanMacroHost
    {
        bool PageExists(string pageName);
        void EnsurePage(string pageName, PageRole role);
        bool StructureExists(string structure);
        void InsertWindowMacro(string file, int variant, string pageName, double xMm, double yMm);
        void InsertPageMacro(string file, string insertAfterPageName);
        void InsertSymbolMacro(string file, int variant, string pageName, double xMm, double yMm);
    }

    /// <summary>Resultado de ejecutar (o simular) un plan.</summary>
    public sealed class ExecutionReport
    {
        public ExecutionReport(bool dryRun)
        {
            DryRun = dryRun;
            Actions = new List<string>();
            Skipped = new List<string>();
        }

        public bool DryRun { get; private set; }
        public IList<string> Actions { get; private set; }
        public IList<string> Skipped { get; private set; }
    }

    /// <summary>
    /// Ejecuta un plan contra un host. En dry_run no toca el host: solo
    /// describe lo que haría (así lo enseña el script host de eplan-mcp
    /// antes del write gate). Regenerar no duplica: las operaciones con
    /// estructura ya presente se saltan.
    /// </summary>
    public sealed class MacroPlanExecutor
    {
        private readonly MacroCatalog _catalog;

        public MacroPlanExecutor(MacroCatalog catalog = null)
        {
            _catalog = catalog ?? MacroCatalog.Default();
        }

        public ExecutionReport Execute(ProjectPlan plan, IEplanMacroHost host, bool dryRun = false)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (!dryRun && host == null) throw new ArgumentNullException("host");
            var report = new ExecutionReport(dryRun);
            string previousPage = null;

            foreach (var page in plan.Pages)
            {
                if (!dryRun) host.EnsurePage(page.Name, page.Role);
                var slot = 0;
                foreach (var op in page.Operations)
                {
                    MacroCatalogEntry entry;
                    if (!_catalog.TryGet(op.Builder, out entry))
                        throw new InvalidOperationException(
                            "Sin macro en catálogo para el builder " + op.Builder + ".");

                    var file = entry.FileFor(op.Variant);
                    var label = op.Kind + " " + file + " variante " + op.Variant +
                                " en página " + page.Name +
                                (op.Structure != null ? " (" + op.Structure + ")" : "");

                    if (!dryRun && op.Structure != null && host.StructureExists(op.Structure))
                    {
                        report.Skipped.Add(label + " — ya existe, no se duplica");
                        continue;
                    }

                    report.Actions.Add(label);
                    if (!dryRun)
                    {
                        // Colocación por defecto: columnas de 80 mm. El
                        // layout fino es del Sprint 4 o de la propia macro.
                        var x = 20 + slot * 80;
                        switch (entry.Kind)
                        {
                            case OperationKind.InsertWindowMacro:
                                host.InsertWindowMacro(file, op.Variant, page.Name, x, 0);
                                break;
                            case OperationKind.InsertSymbolMacro:
                                host.InsertSymbolMacro(file, op.Variant, page.Name, x, 0);
                                break;
                            case OperationKind.InsertPageMacro:
                                host.InsertPageMacro(file, previousPage);
                                break;
                            default:
                                throw new InvalidOperationException(
                                    "El backend de macros no ejecuta " + entry.Kind + ".");
                        }
                    }
                    slot++;
                }
                previousPage = page.Name;
            }
            return report;
        }
    }

    /// <summary>Host en memoria para tests y dry_run sin EPLAN.</summary>
    public sealed class InMemoryMacroHost : IEplanMacroHost
    {
        public InMemoryMacroHost()
        {
            Pages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Structures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Insertions = new List<string>();
        }

        public HashSet<string> Pages { get; private set; }
        public HashSet<string> Structures { get; private set; }
        public IList<string> Insertions { get; private set; }

        public bool PageExists(string pageName) { return Pages.Contains(pageName); }

        public void EnsurePage(string pageName, PageRole role) { Pages.Add(pageName); }

        public bool StructureExists(string structure) { return Structures.Contains(structure); }

        public void InsertWindowMacro(string file, int variant, string pageName, double xMm, double yMm)
        {
            Insertions.Add("WindowMacro " + file + " v" + variant + " @" + pageName);
        }

        public void InsertPageMacro(string file, string insertAfterPageName)
        {
            Insertions.Add("PageMacro " + file + " tras " + (insertAfterPageName ?? "(inicio)"));
        }

        public void InsertSymbolMacro(string file, int variant, string pageName, double xMm, double yMm)
        {
            Insertions.Add("SymbolMacro " + file + " v" + variant + " @" + pageName);
        }
    }
}
