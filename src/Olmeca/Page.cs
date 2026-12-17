using System.Globalization;

namespace Olmeca
{
    /// <summary>
    /// Una página y sus builders. Cada builder añade dispositivos,
    /// conexiones y una operación de macro al plan; nada de coordenadas:
    /// el layout es del framework (Sprint 4) o de la macro (Sprint 2).
    /// </summary>
    public sealed partial class Page
    {
        internal Page(Project project, string name, PageRole role)
        {
            Project = project;
            Plan = new PagePlan(name, role);
        }

        public Project Project { get; private set; }
        public PagePlan Plan { get; private set; }
        public string Name { get { return Plan.Name; } }

        /// <summary>Dispositivo suelto, para lo que no cubre un builder.</summary>
        public Page Device(string tag, string kind, string partNumber = null)
        {
            Plan.Devices.Add(new DevicePlan(tag, kind) { PartNumber = partNumber });
            return this;
        }

        /// <summary>Conexión lógica entre bornes, con potencial.</summary>
        public Page Connect(string source, string target, string potential)
        {
            Plan.Connections.Add(new ConnectionPlan(source, target, potential));
            return this;
        }

        /// <summary>
        /// Acometida y distribución: interruptor general, analizador
        /// opcional y salidas protegidas.
        /// </summary>
        public Page Distribution(double amps, int lines = 1, bool powerMeter = false)
        {
            var main = Add("-Q0", "main_breaker");
            main.Properties["amps"] = Fmt(amps);
            if (powerMeter) Add("-P1", "power_meter");
            for (var i = 1; i <= lines; i++)
            {
                var line = Add("-Q" + i, "line_breaker");
                line.Properties["amps"] = Fmt(amps);
                foreach (var phase in new[] { "L1", "L2", "L3" })
                    Connect("-Q0:" + phase, "-Q" + i + ":" + phase, phase);
            }
            Connect("-Q0:PE", "-X0:PE", "PE");
            Add("-X0", "earth_bar");

            var op = new OperationPlan(OperationKind.InsertPageMacro, "Distribution", powerMeter ? 1 : 0);
            op.Parameters["amps"] = Fmt(amps);
            op.Parameters["lines"] = lines.ToString(CultureInfo.InvariantCulture);
            Plan.Operations.Add(op);
            return this;
        }

        /// <summary>
        /// Una salida de motor completa en una llamada: protección,
        /// contactores según arranque, bornero de campo y motor.
        /// La variante de macro es el índice de <see cref="StartKind"/>.
        /// </summary>
        public Page MotorStarter(int n, double kw, double amps,
            StartKind start = StartKind.Direct,
            ControlKind control = ControlKind.Plc,
            ProtectionKind protection = ProtectionKind.MotorBreaker,
            double cableMm2 = 0)
        {
            var p = "=MOTOR" + n;
            if (cableMm2 <= 0) cableMm2 = Project.MinCableMm2(amps);

            if (protection == ProtectionKind.MotorBreaker)
            {
                var q = Add(p + "-Q1", "motor_breaker");
                q.Properties["setting_a"] = Fmt(amps);
                q.Properties["rated_a"] = Fmt(amps);
            }
            else
            {
                Add(p + "-F1", "fuses");
                var thermal = Add(p + "-F2", "thermal_relay");
                thermal.Properties["setting_a"] = Fmt(amps);
                thermal.Properties["rated_a"] = Fmt(amps);
            }

            switch (start)
            {
                case StartKind.Direct:
                    AddContactor(p + "-KM1", kw);
                    break;
                case StartKind.Reversing:
                    AddContactor(p + "-KM1", kw);
                    AddContactor(p + "-KM2", kw);
                    break;
                case StartKind.StarDelta:
                    AddContactor(p + "-KM1", kw); // línea
                    AddContactor(p + "-KM2", kw); // estrella
                    AddContactor(p + "-KM3", kw); // triángulo
                    Add(p + "-KT1", "timer");
                    break;
                case StartKind.Vfd:
                    var vfd = Add(p + "-U1", "vfd");
                    vfd.Properties["kw"] = Fmt(kw);
                    vfd.WidthMm = 90;
                    vfd.HeightMm = 180;
                    break;
            }

            Add(p + "-X1", "terminal_strip");
            var motor = Add("+FLD-M" + n, "motor");
            motor.Properties["kw"] = Fmt(kw);
            motor.Properties["amps"] = Fmt(amps);
            motor.Properties["cable_mm2"] = Fmt(cableMm2);

            var phases = new[] { "L1", "L2", "L3" };
            var terms = new[] { "U1", "V1", "W1" };
            for (var i = 0; i < 3; i++)
            {
                Connect(p + (protection == ProtectionKind.MotorBreaker ? "-Q1:" : "-F2:") + phases[i], p + "-X1:" + terms[i], phases[i]);
                Connect(p + "-X1:" + terms[i], "+FLD-M" + n + ":" + terms[i], phases[i]);
            }
            Connect(p + "-X1:PE", "+FLD-M" + n + ":PE", "PE");

            AddControl(p, n, control);

            var op = new OperationPlan(OperationKind.InsertWindowMacro, "MotorStarter", (int)start)
            {
                Structure = p + "+CAB"
            };
            op.Parameters["kw"] = Fmt(kw);
            op.Parameters["amps"] = Fmt(amps);
            op.Parameters["control"] = control.ToString();
            op.Parameters["protection"] = protection.ToString();
            op.Parameters["cable_mm2"] = Fmt(cableMm2);
            Plan.Operations.Add(op);
            return this;
        }

        private void AddControl(string p, int n, ControlKind control)
        {
            switch (control)
            {
                case ControlKind.Plc:
                    var dout = Add(p + "-DO", "plc_do");
                    dout.Properties["text"] = "Marcha motor " + n;
                    var din = Add(p + "-DI", "plc_di");
                    din.Properties["text"] = "Fallo motor " + n;
                    break;
                case ControlKind.Pushbuttons:
                    Add(p + "-S1", "pushbutton_start");
                    Add(p + "-S0", "pushbutton_stop");
                    break;
                case ControlKind.SelectorMan0Auto:
                    Add(p + "-S1", "selector_man_0_auto");
                    Add(p + "-S2", "pushbutton_start");
                    Add(p + "-S0", "pushbutton_stop");
                    break;
            }
        }

        private void AddContactor(string tag, double kw)
        {
            var c = Add(tag, "contactor");
            c.Properties["kw"] = Fmt(kw);
        }

        internal DevicePlan Add(string tag, string kind)
        {
            var device = new DevicePlan(tag, kind);
            Plan.Devices.Add(device);
            return device;
        }

        internal static string Fmt(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
