using System.ComponentModel;
using System.Runtime.InteropServices;

static class LinuxClock
{
    // Linux x64 ABI. Keep the libc import out of the WebAssembly build.
    private const int ClockProcessCpuTimeId = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct Timespec
    {
        public long Seconds;
        public long Nanoseconds;
    }

    [DllImport("libc", EntryPoint = "clock_gettime", SetLastError = true)]
    private static extern int ClockGetTime(int clockId, out Timespec value);

    public static long ProcessCpuNanos()
    {
        if (ClockGetTime(ClockProcessCpuTimeId, out var value) != 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        return checked(value.Seconds * 1_000_000_000L + value.Nanoseconds);
    }
}
