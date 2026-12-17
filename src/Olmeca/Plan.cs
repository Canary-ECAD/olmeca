using System.Collections.Generic;

namespace Olmeca
{
    /// <summary>Un dispositivo del plan: tag, tipo y parámetros tipados.</summary>
    public sealed class DevicePlan
    {
        public DevicePlan(string tag, string kind)
        {
            Tag = tag;
            Kind = kind;
            Properties = new Dictionary<string, string>();
            WidthMm = 45;
            HeightMm = 90;
        }

        public string Tag { get; private set; }
        public string Kind { get; private set; }
        public string PartNumber { get; set; }
        public IDictionary<string, string> Properties { get; private set; }

        // Tamaño para el motor de layout (Sprint 4), en mm de página.
        public double WidthMm { get; set; }
        public double HeightMm { get; set; }
    }

    /// <summary>Una conexión lógica entre dos bornes, con su potencial.</summary>
    public sealed class ConnectionPlan
    {
        public ConnectionPlan(string source, string target, string potential)
        {
            Source = source;
            Target = target;
            Potential = potential;
        }

        public string Source { get; private set; }   // "-KM1:2"
        public string Target { get; private set; }   // "-M1:U1"
        public string Potential { get; private set; } // L1, +24V, PE...
    }

    /// <summary>
    /// Una operación ejecutable del plan. El backend de macros (Sprint 2)
    /// la traduce a HEServices.Insert; el de símbolo a símbolo (Sprint 4)
    /// a Function.Create. El plan no sabe nada de EPLAN.
    /// </summary>
    public sealed class OperationPlan
    {
        public OperationPlan(OperationKind kind, string builder, int variant)
        {
            Kind = kind;
            Builder = builder;
            Variant = variant;
            Parameters = new Dictionary<string, string>();
        }

        public OperationKind Kind { get; private set; }
        public string Builder { get; private set; }  // "MotorStarter", "Distribution"...
        public int Variant { get; private set; }     // índice de variante de macro (0-based)
        public string Structure { get; set; }        // "=MOTOR1+CAB"
        public IDictionary<string, string> Parameters { get; private set; }
    }

    /// <summary>Una página del plan con sus dispositivos y operaciones.</summary>
    public sealed class PagePlan
    {
        public PagePlan(string name, PageRole role)
        {
            Name = name;
            Role = role;
            Devices = new List<DevicePlan>();
            Connections = new List<ConnectionPlan>();
            Operations = new List<OperationPlan>();
        }

        public string Name { get; private set; }
        public PageRole Role { get; private set; }
        public IList<DevicePlan> Devices { get; private set; }
        public IList<ConnectionPlan> Connections { get; private set; }
        public IList<OperationPlan> Operations { get; private set; }
    }

    /// <summary>El plan completo: lo que se enseña en dry_run y se ejecuta.</summary>
    public sealed class ProjectPlan
    {
        public ProjectPlan(string name, int voltage, int controlVoltage)
        {
            Name = name;
            Voltage = voltage;
            ControlVoltage = controlVoltage;
            Pages = new List<PagePlan>();
        }

        public string Name { get; private set; }
        public int Voltage { get; private set; }
        public int ControlVoltage { get; private set; }
        public IList<PagePlan> Pages { get; private set; }

        public int DeviceCount
        {
            get { var n = 0; foreach (var p in Pages) n += p.Devices.Count; return n; }
        }

        public int ConnectionCount
        {
            get { var n = 0; foreach (var p in Pages) n += p.Connections.Count; return n; }
        }
    }

    /// <summary>Un problema detectado por Check(), antes de tocar EPLAN.</summary>
    public sealed class PlanIssue
    {
        public PlanIssue(IssueSeverity severity, string code, string message)
        {
            Severity = severity;
            Code = code;
            Message = message;
        }

        public IssueSeverity Severity { get; private set; }
        public string Code { get; private set; }
        public string Message { get; private set; }

        public override string ToString()
        {
            return Severity + " " + Code + ": " + Message;
        }
    }
}
