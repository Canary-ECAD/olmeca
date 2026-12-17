using System.Collections.Generic;
using System.Globalization;

namespace Olmeca
{
    /// <summary>Una señal de PLC con su dirección y texto de función.</summary>
    public sealed class PlcSignal
    {
        public PlcSignal(string address, string text)
        {
            Address = address;
            Text = text;
        }

        public string Address { get; private set; } // "I0.0", "Q1.3", "AI0"...
        public string Text { get; private set; }
    }

    public sealed partial class Page
    {
        /// <summary>
        /// Tarjeta de E/S de PLC con sus canales. Las direcciones se
        /// comprueban en Check(): duplicar una dirección es error.
        /// </summary>
        public Page PlcIo(string cardTag, string kind, IEnumerable<PlcSignal> signals)
        {
            Add(cardTag, kind);
            foreach (var signal in signals)
            {
                var channel = Add(cardTag + ":" + signal.Address, "plc_channel");
                channel.Properties["plc_address"] = signal.Address;
                channel.Properties["text"] = signal.Text;
                var potential = signal.Address.StartsWith("Q") ? "DO" : "DI";
                Connect(cardTag + ":" + signal.Address, "-XPLC:" + signal.Address, potential);
            }
            AddIfMissing("-XPLC", "terminal_strip");
            var op = new OperationPlan(OperationKind.InsertWindowMacro, "PlcIo", 0);
            op.Parameters["card"] = cardTag;
            op.Parameters["kind"] = kind;
            Plan.Operations.Add(op);
            return this;
        }

        /// <summary>
        /// Bornero de campo numerado: count bornas desde start, con
        /// sección. Duplicar número de borna es error en Check().
        /// </summary>
        public Page Terminals(string stripTag, int count, double cableMm2 = 2.5, int start = 1)
        {
            Add(stripTag, "terminal_strip");
            for (var i = 0; i < count; i++)
            {
                var number = start + i;
                var terminal = Add(stripTag + ":" + number, "terminal");
                terminal.Properties["terminal"] = stripTag + ":" +
                    number.ToString(CultureInfo.InvariantCulture);
                terminal.Properties["cable_mm2"] = Fmt(cableMm2);
                terminal.WidthMm = 6;
                terminal.HeightMm = 60;
            }
            var op = new OperationPlan(OperationKind.InsertWindowMacro, "Terminals", 0);
            op.Parameters["strip"] = stripTag;
            op.Parameters["count"] = count.ToString(CultureInfo.InvariantCulture);
            Plan.Operations.Add(op);
            return this;
        }

        /// <summary>Pilotos de señalización en puerta: marcha, fallo, tensión.</summary>
        public Page Signalling(bool running = true, bool fault = true, bool power = true)
        {
            if (power) Add("-H0", "lamp_power");
            if (running) Add("-H1", "lamp_running");
            if (fault) Add("-H2", "lamp_fault");
            AddIfMissing("-XPLC", "terminal_strip");
            if (power) Connect("-H0:X1", "-XPLC:-H0", "+24V");
            if (running) Connect("-H1:X1", "-XPLC:-H1", "+24V");
            if (fault) Connect("-H2:X1", "-XPLC:-H2", "+24V");
            var op = new OperationPlan(OperationKind.InsertSymbolMacro, "Signalling", 0);
            Plan.Operations.Add(op);
            return this;
        }

        /// <summary>Selector MAN-0-AUTO con pulsadores y seta de emergencia.</summary>
        public Page SelectorMan0Auto(string tag = "-S1", bool emergencyStop = true)
        {
            Add(tag, "selector_man_0_auto");
            Add("-S2", "pushbutton_start");
            Add("-S0", "pushbutton_stop");
            if (emergencyStop) Add("-S9", "emergency_stop");
            AddIfMissing("-XPLC", "terminal_strip");
            Connect(tag + ":AUTO", "-XPLC:AUTO", "+24V");
            var op = new OperationPlan(OperationKind.InsertSymbolMacro, "Signalling", 1);
            op.Parameters["selector"] = tag;
            Plan.Operations.Add(op);
            return this;
        }
        private void AddIfMissing(string tag, string kind)
        {
            foreach (var device in Plan.Devices)
                if (device.Tag == tag) return;
            Add(tag, kind);
        }
    }
}
