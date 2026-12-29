using System.Diagnostics;

static class Runner
{
    public static object Measure(IWorkload workload, int loops, int warmup, Action<string>? mark = null,
                                 Func<long>? cpuClock = null)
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
        long before = cpuClock?.Invoke() ?? 0;
        mark?.Invoke("begin");
        long start = Stopwatch.GetTimestamp();
        checksum += workload.RunBatch(loops);
        long end = Stopwatch.GetTimestamp();
        long cpu = (cpuClock?.Invoke() ?? 0) - before;
        mark?.Invoke("end");
        long elapsed = (long)Stopwatch.GetElapsedTime(start, end).TotalNanoseconds;
        if (cpuClock is null)
            return new { checksum, output = workload.Output, ops = workload.Size * loops, wall_ns = elapsed };
        var peak = File.ReadLines("/proc/self/status").First(line => line.StartsWith("VmHWM:"));
        return new {
            checksum, output = workload.Output, ops = workload.Size * loops,
            wall_ns = elapsed, cpu_ns = cpu,
            peak_rss_bytes = long.Parse(peak.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[1]) * 1024
        };
    }
}
