using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using YwOverlay.Controls;
using YwOverlay.Interop;
using YwOverlay.Models;
using YwOverlay.Services;
using YwOverlay.ViewModels;

namespace YwOverlay.Views;

public partial class OverlayWindow : Window
{
    private readonly OverlayViewModel _viewModel;
    private readonly DesktopEmbedService _embedService;
    private readonly GpuDataService _gpuDataService;
    private readonly SystemDataService _systemDataService;
    private readonly SettingsService _settingsService;
    private ProcessPopup? _processPopup;
    private DispatcherTimer? _hoverTimer;
    private bool _isHovering;
    private double _dpiScaleX = 1.0;
    private double _dpiScaleY = 1.0;

    private const int PanelWidth = 50;
    private const int MergedPanelWidth = 90;
    public const int OverlayHeight = 50;

    private MetricGraphControl? _gpuPanel;
    private MetricGraphControl? _systemPanel;
    private MetricGraphControl? _mergedPanel;

    private static readonly Brush s_gpuBrush;
    private static readonly Brush s_vramBrush;
    private static readonly Brush s_cpuBrush;
    private static readonly Brush s_memBrush;

    static OverlayWindow()
    {
        s_gpuBrush = new SolidColorBrush(Color.FromRgb(0x00, 0xFF, 0x60));
        s_gpuBrush.Freeze();
        s_vramBrush = new SolidColorBrush(Color.FromRgb(0x00, 0xCC, 0xFF));
        s_vramBrush.Freeze();
        s_cpuBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xC0, 0x40));
        s_cpuBrush.Freeze();
        s_memBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x60, 0xC0));
        s_memBrush.Freeze();
    }

    public OverlayWindow(OverlayViewModel viewModel, DesktopEmbedService embedService,
        GpuDataService gpuDataService, SystemDataService systemDataService,
        SettingsService settingsService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _embedService = embedService;
        _gpuDataService = gpuDataService;
        _systemDataService = systemDataService;
        _settingsService = settingsService;

        _gpuDataService.DataUpdated += OnDataUpdated;
        _systemDataService.DataUpdated += OnDataUpdated;
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        if (source?.CompositionTarget != null)
        {
            _dpiScaleX = source.CompositionTarget.TransformFromDevice.M11;
            _dpiScaleY = source.CompositionTarget.TransformFromDevice.M22;
        }

        ApplyLayout();

        _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _hoverTimer.Tick += OnHoverCheck;
        _hoverTimer.Start();
    }

    /// <summary>
    /// 設定変更時に呼ぶ。表示モード/可視性に応じてパネルを再構築し、ウィンドウサイズを再配置。
    /// </summary>
    public void ApplyLayout()
    {
        var s = _settingsService.Settings;
        PanelHost.Children.Clear();
        _gpuPanel = _systemPanel = _mergedPanel = null;

        int width;

        if (s.Merged)
        {
            // マージ: 1 パネルに有効グループの全系列を重ねる (最大 4 系列、ラベルは 2 列配置)
            if (!s.ShowGpu && !s.ShowSystem)
            {
                Hide();
                return;
            }

            _mergedPanel = new MetricGraphControl
            {
                Width = MergedPanelWidth,
                Height = OverlayHeight,
                LabelColumns = 2,
            };
            PanelHost.Children.Add(_mergedPanel);
            width = MergedPanelWidth;
        }
        else
        {
            // 分離: グループごとに横並び (各 2 系列・幅 50)
            if (s.ShowGpu)
            {
                _gpuPanel = new MetricGraphControl { Width = PanelWidth, Height = OverlayHeight };
                PanelHost.Children.Add(_gpuPanel);
            }
            if (s.ShowSystem)
            {
                _systemPanel = new MetricGraphControl { Width = PanelWidth, Height = OverlayHeight };
                PanelHost.Children.Add(_systemPanel);
            }

            int visibleCount = PanelHost.Children.Count;
            if (visibleCount == 0)
            {
                Hide();
                return;
            }
            width = PanelWidth * visibleCount;
        }

        Show();
        _embedService.Embed(this, width, OverlayHeight);

        UpdatePanels();
    }

    private void OnHoverCheck(object? sender, EventArgs e)
    {
        if (!Win32Interop.GetCursorPos(out var cursor)) return;

        double cursorLogX = cursor.X * _dpiScaleX;
        double cursorLogY = cursor.Y * _dpiScaleY;

        bool inside = cursorLogX >= Left && cursorLogX < Left + Width
                   && cursorLogY >= Top && cursorLogY < Top + Height;

        if (inside && !_isHovering)
        {
            _isHovering = true;
            ShowProcessPopup(cursorLogX, cursorLogY);
        }
        else if (!inside && _isHovering)
        {
            if (_processPopup is { IsVisible: true })
            {
                bool insidePopup = cursorLogX >= _processPopup.Left
                    && cursorLogX < _processPopup.Left + _processPopup.ActualWidth
                    && cursorLogY >= _processPopup.Top
                    && cursorLogY < _processPopup.Top + _processPopup.ActualHeight;
                if (insidePopup) return;
            }

            _isHovering = false;
            _processPopup?.Hide();
        }
    }

    private void ShowProcessPopup(double cursorX, double cursorY)
    {
        _viewModel.RefreshProcessesCommand.Execute(null);

        if (_processPopup == null || !_processPopup.IsLoaded)
        {
            _processPopup = new ProcessPopup(_viewModel);
        }

        _processPopup.UpdateData();

        double x = Left - _processPopup.Width - 4;
        double y = Top;

        if (x < 0) x = Left + Width + 4;

        _processPopup.Left = x;
        _processPopup.Top = y;
        _processPopup.Show();
    }

    private void OnDataUpdated()
    {
        Dispatcher.BeginInvoke(UpdatePanels);
    }

    private void UpdatePanels()
    {
        _viewModel.UpdateFromService();

        var s = _settingsService.Settings;
        var gpuHistory = _gpuDataService.GpuHistory.ToList();
        var vramHistory = _gpuDataService.VramHistory.ToList();
        var cpuHistory = _systemDataService.CpuHistory.ToList();
        var memHistory = _systemDataService.MemHistory.ToList();

        if (_mergedPanel != null)
        {
            var list = new List<MetricSeries>();
            if (s.ShowGpu)
            {
                list.Add(new MetricSeries { Label = $"G:{_viewModel.GpuUsage}%", Brush = s_gpuBrush, History = gpuHistory });
                list.Add(new MetricSeries { Label = $"V:{_viewModel.VramUsedGB:F1}G", Brush = s_vramBrush, History = vramHistory });
            }
            if (s.ShowSystem)
            {
                list.Add(new MetricSeries { Label = $"C:{_systemDataService.CpuUsage:F0}%", Brush = s_cpuBrush, History = cpuHistory });
                list.Add(new MetricSeries { Label = $"M:{_systemDataService.MemUsedGB:F1}G", Brush = s_memBrush, History = memHistory });
            }
            _mergedPanel.Series = list;
            _mergedPanel.InvalidateVisual();
        }

        if (_gpuPanel != null)
        {
            _gpuPanel.Series = new[]
            {
                new MetricSeries { Label = $"G:{_viewModel.GpuUsage}%", Brush = s_gpuBrush, History = gpuHistory },
                new MetricSeries { Label = $"V:{_viewModel.VramUsedGB:F1}G", Brush = s_vramBrush, History = vramHistory },
            };
            _gpuPanel.InvalidateVisual();
        }

        if (_systemPanel != null)
        {
            _systemPanel.Series = new[]
            {
                new MetricSeries { Label = $"C:{_systemDataService.CpuUsage:F0}%", Brush = s_cpuBrush, History = cpuHistory },
                new MetricSeries { Label = $"M:{_systemDataService.MemUsedGB:F1}G", Brush = s_memBrush, History = memHistory },
            };
            _systemPanel.InvalidateVisual();
        }
    }
}
