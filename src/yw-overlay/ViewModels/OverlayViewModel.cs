using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YwOverlay.Models;
using YwOverlay.Services;

namespace YwOverlay.ViewModels;

public partial class OverlayViewModel : ObservableObject
{
    private readonly GpuDataService _gpuDataService;

    [ObservableProperty] private string _gpuName = "Initializing...";
    [ObservableProperty] private uint _gpuUsage;
    [ObservableProperty] private double _vramUsedGB;
    [ObservableProperty] private double _vramTotalGB;
    [ObservableProperty] private double _vramUsagePercent;
    [ObservableProperty] private bool _isProcessPopupOpen;

    public ObservableCollection<GpuProcessInfo> Processes { get; } = new();

    public GpuDataService DataService => _gpuDataService;

    public OverlayViewModel(GpuDataService gpuDataService)
    {
        _gpuDataService = gpuDataService;
    }

    public void UpdateFromService()
    {
        GpuName = _gpuDataService.GpuName;
        GpuUsage = _gpuDataService.GpuUsage;
        VramUsedGB = _gpuDataService.VramUsed / (1024.0 * 1024.0 * 1024.0);
        VramTotalGB = _gpuDataService.VramTotal / (1024.0 * 1024.0 * 1024.0);
        VramUsagePercent = _gpuDataService.VramUsagePercent;
    }

    [RelayCommand]
    private void RefreshProcesses()
    {
        Processes.Clear();
        var topProcesses = GpuProcessService.GetTopProcesses(10);
        foreach (var proc in topProcesses)
        {
            Processes.Add(proc);
        }
        IsProcessPopupOpen = true;
    }
}
