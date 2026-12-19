using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;

[System.Runtime.Versioning.SupportedOSPlatform("browser")]
public static partial class Program
{
    [JSImport("globalThis.benchMark")]
    internal static partial void Mark(string phase);

    public static void Main() { }
    [JSExport]
    public static string Version() => ".NET " + Environment.Version;

    [JSExport]
    public static string Measure(string id, string json, int loops, int warmup)
    {
        using var input = JsonDocument.Parse(json);
        var workload = Registry.Prepare(id, input.RootElement);
        return JsonSerializer.Serialize(Runner.Measure(workload, loops, warmup, Mark));
    }
}
