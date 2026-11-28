using System.Runtime.InteropServices;

namespace YTLite.Services;

/// <summary>
/// Win32 DWM & non-client helpers for Windows 11 borderless dark chrome, rounded corners,
/// crisp monitor-aware maximize bounds, drag-move, and 8-edge resize hit-testing.
/// </summary>
public static class NativeWindowHelper
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeFallback = 19;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwcpRound = 2;

    private const int SwRestore = 9;
    private const int SwShow = 5;
    private const int WmNclButtonDown = 0x00A1;
    private const int HtCaption = 2;
    private const int MonitorDefaultToNearest = 2;

    public const int WmNcCalcSize = 0x0083;
    public const int WmNcHitTest = 0x0084;

    private const int HtLeft = 10;
    private const int HtRight = 11;
    private const int HtTop = 12;
    private const int HtTopLeft = 13;
    private const int HtTopRight = 14;
    private const int HtBottom = 15;
    private const int HtBottomLeft = 16;
    private const int HtBottomRight = 17;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NcCalcSizeParams
    {
        public Rect Rgrc0;
        public Rect Rgrc1;
        public Rect Rgrc2;
        public IntPtr Lppos;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int CbSize;
        public Rect RcMonitor;
        public Rect RcWork;
        public int DwFlags;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MonitorInfo lpmi);

    public static void ApplyDarkTitleBar(IntPtr hwnd) => ApplyWindows11Chrome(hwnd);

    public static void ApplyWindows11Chrome(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        int useDark = 1;
        if (DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
        {
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeFallback, ref useDark, sizeof(int));
        }

        int roundPref = DwmwcpRound;
        _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref roundPref, sizeof(int));

        // Subtle #262626 hairline border around window on Windows 11.
        int borderColorRef = 0x00262626;
        _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref borderColorRef, sizeof(int));
    }

    public static void StartWindowDrag(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        _ = ReleaseCapture();
        _ = SendMessage(hwnd, WmNclButtonDown, new IntPtr(HtCaption), IntPtr.Zero);
    }

    public static bool HandleNcCalcSize(IntPtr hwnd, ref Message m, bool isFullscreen)
    {
        if (m.Msg != WmNcCalcSize || m.WParam == IntPtr.Zero)
        {
            return false;
        }

        if (isFullscreen || IsZoomed(hwnd))
        {
            var ncParams = Marshal.PtrToStructure<NcCalcSizeParams>(m.LParam);
            var hMon = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (hMon != IntPtr.Zero)
            {
                var info = new MonitorInfo { CbSize = Marshal.SizeOf<MonitorInfo>() };
                if (GetMonitorInfoW(hMon, ref info))
                {
                    ncParams.Rgrc0 = isFullscreen ? info.RcMonitor : info.RcWork;
                    Marshal.StructureToPtr(ncParams, m.LParam, fDeleteOld: false);
                }
            }
        }

        m.Result = IntPtr.Zero;
        return true;
    }

    public static IntPtr HitTestResizeBorder(Form form, Point screenPoint, int borderThickness)
    {
        if (form.WindowState != FormWindowState.Normal || borderThickness <= 0)
        {
            return IntPtr.Zero;
        }

        var client = form.PointToClient(screenPoint);
        var w = form.ClientSize.Width;
        var h = form.ClientSize.Height;

        var left = client.X < borderThickness;
        var right = client.X >= w - borderThickness;
        var top = client.Y < borderThickness;
        var bottom = client.Y >= h - borderThickness;

        if (top && left) return new IntPtr(HtTopLeft);
        if (top && right) return new IntPtr(HtTopRight);
        if (bottom && left) return new IntPtr(HtBottomLeft);
        if (bottom && right) return new IntPtr(HtBottomRight);
        if (left) return new IntPtr(HtLeft);
        if (right) return new IntPtr(HtRight);
        if (top) return new IntPtr(HtTop);
        if (bottom) return new IntPtr(HtBottom);

        return IntPtr.Zero;
    }

    public static void BringWindowToFront(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        _ = ShowWindow(hwnd, IsIconic(hwnd) ? SwRestore : SwShow);
        _ = SetForegroundWindow(hwnd);
    }
}
