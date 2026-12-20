import time
from pathlib import Path


def cpu_ticks():
    fields = Path("/proc/self/stat").read_text().rsplit(")", 1)[1].split()
    return int(fields[11]) + int(fields[12])


def measure(workload, loops, warmup, *, procfs=True, mark=None):
    if mark is not None:
        mark("warmup")
    checksum = workload.run_batch(warmup)
    if mark is not None:
        for _ in range(2):
            mark("warmup")
            if workload.run_batch(warmup) != checksum:
                raise ValueError("Unstable warmup result")
    before = cpu_ticks() if procfs else None
    if mark is not None:
        mark("begin")
    start = time.perf_counter_ns()
    checksum += workload.run_batch(loops)
    elapsed = time.perf_counter_ns() - start
    if mark is not None:
        mark("end")
    if not procfs:
        return dict(checksum=checksum, output=workload.output, ops=workload.size * loops, wall_ns=elapsed)
    cpu = cpu_ticks() - before
    status = Path("/proc/self/status").read_text().splitlines()
    peak = next(line for line in status if line.startswith("VmHWM:"))
    return dict(checksum=checksum, output=workload.output, ops=workload.size * loops,
                wall_ns=elapsed, cpu_ticks=cpu, peak_rss_bytes=int(peak.split()[1]) * 1024)
