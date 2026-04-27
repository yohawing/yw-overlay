using System;
using System.Windows;
using System.Windows.Interop;
using YwOverlay.Interop;

namespace YwOverlay.Services;

public sealed class DesktopEmbedService
{
    private IntPtr _wpfHwnd;
    private Window? _window;
    private bool _alwaysOnTop;

    public bool Embed(Window window, int width, int height)
    {
        _window = window;

        var helper = new WindowInteropHelper(window);
        _wpfHwnd = helper.Handle;
        if (_wpfHwnd == IntPtr.Zero)
            return false;

        // クリック透過: WS_EX_TRANSPARENT + WS_EX_TOOLWINDOW（タスクバー非表示）
        int exStyle = Win32Interop.GetWindowLong(_wpfHwnd, Win32Interop.GWL_EXSTYLE);
        exStyle |= Win32Interop.WS_EX_TRANSPARENT;
        exStyle |= Win32Interop.WS_EX_TOOLWINDOW;
        exStyle &= ~Win32Interop.WS_EX_APPWINDOW;
        Win32Interop.SetWindowLong(_wpfHwnd, Win32Interop.GWL_EXSTYLE, exStyle);

        PositionWindow(width, height);
        ApplyTopmost();
        return true;
    }

    public bool ReEmbed(int width, int height)
    {
        if (_window == null || _wpfHwnd == IntPtr.Zero) return false;
        PositionWindow(width, height);
        ApplyTopmost();
        return true;
    }

    public void SetAlwaysOnTop(bool alwaysOnTop)
    {
        _alwaysOnTop = alwaysOnTop;
        if (_window != null)
            ApplyTopmost();
    }

    private void ApplyTopmost()
    {
        if (_window == null) return;
        _window.Topmost = _alwaysOnTop;

        // WS_EX_TRANSPARENT 等の ex-style 変更後に Topmost が効かないケースがあるため、
        // SetWindowPos で HWND_TOPMOST/NOTOPMOST を明示的に再適用する。
        if (_wpfHwnd != IntPtr.Zero)
        {
            var after = _alwaysOnTop ? Win32Interop.HWND_TOPMOST : Win32Interop.HWND_NOTOPMOST;
            Win32Interop.SetWindowPos(_wpfHwnd, after, 0, 0, 0, 0,
                Win32Interop.SWP_NOMOVE | Win32Interop.SWP_NOSIZE | Win32Interop.SWP_NOACTIVATE);
        }
    }

    private void PositionWindow(int width, int height)
    {
        var hMonitor = Win32Interop.MonitorFromWindow(_wpfHwnd, Win32Interop.MONITOR_DEFAULTTOPRIMARY);
        var mi = new Win32Interop.MONITORINFO
        {
            cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Win32Interop.MONITORINFO>()
        };
        Win32Interop.GetMonitorInfo(hMonitor, ref mi);

        var source = HwndSource.FromHwnd(_wpfHwnd);
        double dpiScaleX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
        double dpiScaleY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

        double logicalRight = mi.rcMonitor.Right * dpiScaleX;
        double logicalTop = mi.rcMonitor.Top * dpiScaleY;

        _window!.Left = logicalRight - width - 8;
        _window.Top = logicalTop + 8;
        _window.Width = width;
        _window.Height = height;
    }

    public bool IsEmbedded => true;
}
