using System;
using System.Runtime.InteropServices;
using System.Text;

namespace YwOverlay.Interop;

internal enum NvmlReturn : uint
{
    Success = 0,
    Uninitialized = 1,
    InvalidArgument = 2,
    NotSupported = 3,
    NoPermission = 4,
    NotFound = 6,
    InsufficientSize = 7,
    Unknown = 999
}

[StructLayout(LayoutKind.Sequential)]
internal struct NvmlUtilization
{
    public uint Gpu;    // GPU使用率 0-100%
    public uint Memory; // メモリコントローラ使用率 0-100%
}

[StructLayout(LayoutKind.Sequential)]
internal struct NvmlMemory
{
    public ulong Total; // 総VRAM (bytes)
    public ulong Free;  // 空きVRAM (bytes)
    public ulong Used;  // 使用中VRAM (bytes)
}

internal static class NvmlInterop
{
    private const string NVML_DLL = "nvml.dll";

    [DllImport(NVML_DLL, EntryPoint = "nvmlInit_v2")]
    public static extern NvmlReturn Init();

    [DllImport(NVML_DLL, EntryPoint = "nvmlShutdown")]
    public static extern NvmlReturn Shutdown();

    [DllImport(NVML_DLL, EntryPoint = "nvmlDeviceGetCount_v2")]
    public static extern NvmlReturn DeviceGetCount(out uint deviceCount);

    [DllImport(NVML_DLL, EntryPoint = "nvmlDeviceGetHandleByIndex_v2")]
    public static extern NvmlReturn DeviceGetHandleByIndex(uint index, out IntPtr device);

    [DllImport(NVML_DLL, EntryPoint = "nvmlDeviceGetName")]
    public static extern NvmlReturn DeviceGetName(IntPtr device, StringBuilder name, uint length);

    [DllImport(NVML_DLL, EntryPoint = "nvmlDeviceGetUtilizationRates")]
    public static extern NvmlReturn DeviceGetUtilizationRates(IntPtr device, ref NvmlUtilization utilization);

    [DllImport(NVML_DLL, EntryPoint = "nvmlDeviceGetMemoryInfo")]
    public static extern NvmlReturn DeviceGetMemoryInfo(IntPtr device, ref NvmlMemory memory);
}
