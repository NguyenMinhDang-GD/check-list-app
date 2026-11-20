using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace GameChecklist.App.Helpers;

/// <summary>
/// Applies window-level alpha opacity via Win32 WS_EX_LAYERED without requiring WPF AllowsTransparency=True.
/// Preserves native WindowChrome resize/Aero Snap and adds zero GPU compositing overhead at 100% opacity.
/// </summary>
public static class WindowOpacityHelper
{
    private const int GwlExStyle = -20;
    private const long WsExLayered = 0x00080000L;
    private const uint LwaAlpha = 0x00000002;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

    public static void ApplyOpacity(Window window, double opacity)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var clamped = Math.Clamp(opacity, 0.4, 1.0);
        var exStyle = GetWindowLongPtrCompat(hwnd, GwlExStyle).ToInt64();

        if (clamped >= 0.995)
        {
            if ((exStyle & WsExLayered) != 0)
            {
                SetLayeredWindowAttributes(hwnd, 0, 255, LwaAlpha);
                SetWindowLongPtrCompat(hwnd, GwlExStyle, new IntPtr(exStyle & ~WsExLayered));
            }
            return;
        }

        if ((exStyle & WsExLayered) == 0)
        {
            SetWindowLongPtrCompat(hwnd, GwlExStyle, new IntPtr(exStyle | WsExLayered));
        }

        var alpha = (byte)Math.Clamp((int)Math.Round(clamped * 255.0), 102, 255);
        SetLayeredWindowAttributes(hwnd, 0, alpha, LwaAlpha);
    }

    private static IntPtr GetWindowLongPtrCompat(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8
            ? GetWindowLongPtr64(hWnd, nIndex)
            : new IntPtr(GetWindowLong32(hWnd, nIndex));

    private static IntPtr SetWindowLongPtrCompat(IntPtr hWnd, int nIndex, IntPtr newLong) =>
        IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, nIndex, newLong)
            : new IntPtr(SetWindowLong32(hWnd, nIndex, newLong.ToInt32()));
}
