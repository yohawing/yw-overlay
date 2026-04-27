using System;
using System.Collections.Generic;
using System.Diagnostics;
using Timer = System.Threading.Timer;
using YwOverlay.Interop;

namespace YwOverlay.Services;

public sealed class SystemDataService : IDisposable
{
    private readonly Timer _timer;
    private PerformanceCounter? _cpuCounter;
    private bool _initialized;

    public double CpuUsage { get; private set; }
    public double MemUsedGB { get; private set; }
    public double MemTotalGB { get; private set; }
    public double MemUsagePercent { get; private set; }

    public Queue<double> CpuHistory { get; } = new(60);
    public Queue<double> MemHistory { get; } = new(60);

    public event Action? DataUpdated;

    public SystemDataService()
    {
        _timer = new Timer(Poll, null, Timeout.Infinite, Timeout.Infinite);
    }

    public bool Initialize()
    {
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total", readOnly: true);
            _cpuCounter.NextValue(); // 初回は 0 を返すので捨てる
        }
        catch
        {
            return false;
        }

        _initialized = true;
        _timer.Change(0, 1000);
        return true;
    }

    private void Poll(object? state)
    {
        if (!_initialized) return;

        try
        {
            CpuUsage = _cpuCounter?.NextValue() ?? 0;
        }
        catch
        {
            CpuUsage = 0;
        }

        var ms = new Win32Interop.MEMORYSTATUSEX
        {
            dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Win32Interop.MEMORYSTATUSEX>()
        };
        if (Win32Interop.GlobalMemoryStatusEx(ref ms))
        {
            ulong used = ms.ullTotalPhys - ms.ullAvailPhys;
            MemTotalGB = ms.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
            MemUsedGB = used / (1024.0 * 1024.0 * 1024.0);
            MemUsagePercent = ms.ullTotalPhys > 0 ? (double)used / ms.ullTotalPhys * 100.0 : 0;
        }

        if (CpuHistory.Count >= 60) CpuHistory.Dequeue();
        CpuHistory.Enqueue(CpuUsage);

        if (MemHistory.Count >= 60) MemHistory.Dequeue();
        MemHistory.Enqueue(MemUsagePercent);

        DataUpdated?.Invoke();
    }

    public void Dispose()
    {
        _timer.Dispose();
        _cpuCounter?.Dispose();
        _initialized = false;
    }
}
