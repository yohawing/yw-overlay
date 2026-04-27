using System;
using System.Collections.Generic;
using System.Text;
using Timer = System.Threading.Timer;
using YwOverlay.Interop;

namespace YwOverlay.Services;

public sealed class GpuDataService : IDisposable
{
    private readonly Timer _timer;
    private IntPtr _device;
    private bool _initialized;

    public string GpuName { get; private set; } = "Unknown GPU";
    public uint GpuUsage { get; private set; }
    public ulong VramUsed { get; private set; }
    public ulong VramTotal { get; private set; }
    public double VramUsagePercent => VramTotal > 0 ? (double)VramUsed / VramTotal * 100.0 : 0;

    public Queue<double> GpuHistory { get; } = new(60);
    public Queue<double> VramHistory { get; } = new(60);

    public event Action? DataUpdated;

    public GpuDataService()
    {
        _timer = new Timer(Poll, null, Timeout.Infinite, Timeout.Infinite);
    }

    public bool Initialize()
    {
        var result = NvmlInterop.Init();
        if (result != NvmlReturn.Success)
            return false;

        result = NvmlInterop.DeviceGetHandleByIndex(0, out _device);
        if (result != NvmlReturn.Success)
        {
            NvmlInterop.Shutdown();
            return false;
        }

        var nameBuilder = new StringBuilder(256);
        if (NvmlInterop.DeviceGetName(_device, nameBuilder, 256) == NvmlReturn.Success)
            GpuName = nameBuilder.ToString();

        _initialized = true;
        _timer.Change(0, 1000); // 即時開始、1秒間隔
        return true;
    }

    private void Poll(object? state)
    {
        if (!_initialized) return;

        var util = new NvmlUtilization();
        if (NvmlInterop.DeviceGetUtilizationRates(_device, ref util) == NvmlReturn.Success)
        {
            GpuUsage = util.Gpu;
        }

        var mem = new NvmlMemory();
        if (NvmlInterop.DeviceGetMemoryInfo(_device, ref mem) == NvmlReturn.Success)
        {
            VramUsed = mem.Used;
            VramTotal = mem.Total;
        }

        // 履歴に追加（最大60件）
        if (GpuHistory.Count >= 60) GpuHistory.Dequeue();
        GpuHistory.Enqueue(GpuUsage);

        if (VramHistory.Count >= 60) VramHistory.Dequeue();
        VramHistory.Enqueue(VramUsagePercent);

        DataUpdated?.Invoke();
    }

    public void Dispose()
    {
        _timer.Dispose();
        if (_initialized)
        {
            NvmlInterop.Shutdown();
            _initialized = false;
        }
    }
}
