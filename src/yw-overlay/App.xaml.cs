using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using YwOverlay.Services;
using YwOverlay.ViewModels;
using YwOverlay.Views;
using Hardcodet.Wpf.TaskbarNotification;

namespace YwOverlay;

public partial class App : Application
{
    private TaskbarIcon? _trayIcon;
    private GpuDataService? _gpuDataService;
    private SystemDataService? _systemDataService;
    private OverlayWindow? _overlayWindow;
    private SettingsService? _settingsService;
    private DesktopEmbedService? _embedService;
    private Icon? _trayIconImage;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _settingsService = new SettingsService();
        _settingsService.Load();

        _gpuDataService = new GpuDataService();
        if (!_gpuDataService.Initialize())
        {
            MessageBox.Show(
                "NVIDIA GPU が検出できませんでした。\nnvml.dll が見つからないか、NVIDIA ドライバーがインストールされていない可能性があります。",
                "yw-overlay",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        _systemDataService = new SystemDataService();
        _systemDataService.Initialize();

        var viewModel = new OverlayViewModel(_gpuDataService);

        _embedService = new DesktopEmbedService();
        _embedService.SetAlwaysOnTop(_settingsService.Settings.AlwaysOnTop);

        _overlayWindow = new OverlayWindow(viewModel, _embedService, _gpuDataService, _systemDataService, _settingsService);
        _overlayWindow.Show();

        _trayIconImage = CreateTrayIcon();
        _trayIcon = new TaskbarIcon
        {
            Icon = _trayIconImage,
            ToolTipText = "yw-overlay",
            MenuActivation = PopupActivationMode.RightClick,
            ContextMenu = CreateContextMenu()
        };
    }

    private System.Windows.Controls.ContextMenu CreateContextMenu()
    {
        var menu = new System.Windows.Controls.ContextMenu();

        var settingsItem = new System.Windows.Controls.MenuItem { Header = "設定 (_S)..." };
        settingsItem.Click += (_, _) => OpenSettings();
        menu.Items.Add(settingsItem);

        var reEmbedItem = new System.Windows.Controls.MenuItem { Header = "再配置 (_R)" };
        reEmbedItem.Click += (_, _) => _overlayWindow?.ApplyLayout();
        menu.Items.Add(reEmbedItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var exitItem = new System.Windows.Controls.MenuItem { Header = "終了 (_X)" };
        exitItem.Click += (_, _) => Shutdown();
        menu.Items.Add(exitItem);

        return menu;
    }

    private void OpenSettings()
    {
        if (_settingsService == null || _embedService == null) return;

        var dlg = new SettingsWindow(_settingsService);
        if (dlg.ShowDialog() == true)
        {
            _embedService.SetAlwaysOnTop(_settingsService.Settings.AlwaysOnTop);
            _overlayWindow?.ApplyLayout();
        }
    }

    /// <summary>
    /// 3 本バー (緑/橙/桃) のトレイアイコンを動的生成。
    /// </summary>
    private static Icon CreateTrayIcon()
    {
        const int size = 32;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(Color.Transparent);

            int barWidth = 8;
            int gap = 2;
            int totalWidth = barWidth * 3 + gap * 2;
            int startX = (size - totalWidth) / 2;
            int baseY = size - 4;

            DrawBar(g, startX,                  baseY, barWidth, 22, Color.FromArgb(0x00, 0xFF, 0x60));
            DrawBar(g, startX + barWidth + gap, baseY, barWidth, 14, Color.FromArgb(0xFF, 0xC0, 0x40));
            DrawBar(g, startX + (barWidth + gap) * 2, baseY, barWidth, 18, Color.FromArgb(0xFF, 0x60, 0xC0));
        }

        IntPtr hIcon = bmp.GetHicon();
        var icon = (Icon)Icon.FromHandle(hIcon).Clone();
        Interop.Win32Interop.DestroyIcon(hIcon);
        return icon;
    }

    private static void DrawBar(Graphics g, int x, int baseY, int width, int height, Color color)
    {
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, x, baseY - height, width, height);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _trayIconImage?.Dispose();
        _overlayWindow?.Close();
        _systemDataService?.Dispose();
        _gpuDataService?.Dispose();
        base.OnExit(e);
    }
}
