// 現在未使用 — Windows 11でProgman/WorkerW埋め込みが機能しない環境のため、
// トップレベルウィンドウ方式（DesktopEmbedService）に切り替え済み。
// 将来WorkerW埋め込みを再度試す場合のために残しておく。

using System;

namespace YwOverlay.Interop;

internal static class DesktopWorkerW
{
    public static IntPtr FindWorkerW()
    {
        var progman = Win32Interop.FindWindow("Progman", null);
        if (progman == IntPtr.Zero)
            return IntPtr.Zero;

        Win32Interop.SendMessageTimeout(
            progman, 0x052C, new IntPtr(0xD), IntPtr.Zero,
            Win32Interop.SMTO_NORMAL, 1000, out _);
        Win32Interop.SendMessageTimeout(
            progman, 0x052C, new IntPtr(0xD), new IntPtr(1),
            Win32Interop.SMTO_NORMAL, 1000, out _);

        IntPtr workerW = IntPtr.Zero;

        Win32Interop.EnumWindows((hWnd, _) =>
        {
            var shellView = Win32Interop.FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView != IntPtr.Zero)
            {
                var nextWorkerW = Win32Interop.FindWindowEx(IntPtr.Zero, hWnd, "WorkerW", null);
                if (nextWorkerW != IntPtr.Zero)
                    workerW = nextWorkerW;
            }
            return true;
        }, IntPtr.Zero);

        if (workerW == IntPtr.Zero)
        {
            var shellView = Win32Interop.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView != IntPtr.Zero)
                workerW = progman;
        }

        return workerW;
    }
}
