using System.Diagnostics;

static class Runner
{
    static long CpuTicks()
    {
        var stat = File.ReadAllText("/proc/self/stat");
        var fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ');
        return long.Parse(fields[11]) + long.Parse(fields[12]);
    }

    public static object Measure(IWorkload workload, int loops, int warmup, Action<string>? mark = null)
    {
        mark?.Invoke("warmup");
        long checksum = workload.RunBatch(warmup);
        if (mark != null)
        {
            for (int i = 0; i < 2; i++)
            {
                mark("warmup");
                if (workload.RunBatch(warmup) != checksum) throw new InvalidOperationException("Unstable warmup result");
            }
        }
        long before = OperatingSystem.IsBrowser() ? 0 : CpuTicks();
        mark?.Invoke("begin");
        long start = Stopwatch.GetTimestamp();
        checksum += workload.RunBatch(loops);
        long elapsed = (long)Stopwatch.GetElapsedTime(start).TotalNanoseconds;
        mark?.Invoke("end");
        if (OperatingSystem.IsBrowser())
            return new { checksum, output = workload.Output, ops = workload.Size * loops, wall_ns = elapsed };
        long cpu = CpuTicks() - before;
        var peak = File.ReadLines("/proc/self/status").First(line => line.StartsWith("VmHWM:"));
        return new {
            checksum, output = workload.Output, ops = workload.Size * loops,
            wall_ns = elapsed, cpu_ticks = cpu,
            peak_rss_bytes = long.Parse(peak.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[1]) * 1024
        };
    }
}
