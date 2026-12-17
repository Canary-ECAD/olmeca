using System.Collections.Generic;

namespace Olmeca
{
    /// <summary>A plan device: tag, kind and typed parameters.</summary>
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

        // Size for the layout engine (Sprint 4), in page mm.
        public double WidthMm { get; set; }
        public double HeightMm { get; set; }
    }

    /// <summary>A logical connection between two terminals, with its potential.</summary>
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
    /// An executable plan operation. The macro backend (Sprint 2)
    /// translates it to HEServices.Insert; the symbol-by-symbol backend (Sprint 4)
    /// to Function.Create. The plan knows nothing about EPLAN.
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
        public int Variant { get; private set; }     // macro variant index (0-based)
        public string Structure { get; set; }        // "=MOTOR1+CAB"
        public IDictionary<string, string> Parameters { get; private set; }
    }

    /// <summary>A plan page with its devices and operations.</summary>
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

    /// <summary>The full plan: what dry_run shows and what gets executed.</summary>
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

    /// <summary>An issue found by Check(), before touching EPLAN.</summary>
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
