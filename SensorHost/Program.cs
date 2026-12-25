using System.Globalization;
using System.Text;
using LibreHardwareMonitor.Hardware;

// Only CPU hardware is enabled. No fan/control writes or driver installation.
static class Program
{
    static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
    static string Row(string id, string name, string type, double value) =>
        string.Join("\t", B64(id), B64(name), type, value.ToString("R", CultureInfo.InvariantCulture));

    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--self-test")
        {
            // No Computer.Open(): no hardware or driver operation.
            var c = new Computer { IsCpuEnabled = true };
            Console.WriteLine("PASS: sensor host runtime and library");
            return 0;
        }
        if (args.Length != 1 || args[0] != "--pipe") return 2;
        var computer = new Computer { IsCpuEnabled = true };
        try
        {
            computer.Open();
            string? request;
            while ((request = Console.ReadLine()) != null)
            {
                if (!long.TryParse(request, NumberStyles.None, CultureInfo.InvariantCulture, out long seq)) return 2;
                var fields = new List<string> { "SHUVI1", seq.ToString(CultureInfo.InvariantCulture) };
                foreach (IHardware hardware in computer.Hardware)
                {
                    if (hardware.HardwareType != HardwareType.Cpu) continue;
                    hardware.Update();
                    fields.Add(Row(hardware.Identifier.ToString(), hardware.Name, "CpuHardware", 0));
                    foreach (ISensor sensor in hardware.Sensors)
                    {
                        if (!sensor.Value.HasValue) continue;
                        string type = sensor.SensorType.ToString();
                        if (type != "Temperature" && type != "Voltage" && type != "Power" && type != "Clock" && type != "Load") continue;
                        float value = sensor.Value.Value;
                        if (float.IsNaN(value) || float.IsInfinity(value)) continue;
                        fields.Add(Row(sensor.Identifier.ToString(), sensor.Name, type, value));
                    }
                }
                Console.WriteLine(string.Join("\t", fields));
                Console.Out.Flush();
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("ERROR\t" + B64(ex.Message));
            Console.Out.Flush();
            return 1;
        }
        finally { computer.Close(); }
    }
}
