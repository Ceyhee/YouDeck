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
    private const int DwmwcpDoNotRound = 1;
    private const int DwmwcpRound = 2;

    private const int GwlStyle = -16;
    private const long WsCaption = 0x00C00000L;
    private const long WsThickFrame = 0x00040000L;
    private const long WsSysMenu = 0x00080000L;
    private const long WsMinimizeBox = 0x00020000L;
    private const long WsMaximizeBox = 0x00010000L;
    private const long FullscreenStrippedStyles = WsCaption | WsThickFrame | WsSysMenu | WsMinimizeBox | WsMaximizeBox;

    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpFrameChanged = 0x0020;
    private const uint SwpShowWindow = 0x0040;
    private const uint SwpNoOwnerZOrder = 0x0200;

    public const int WsExNoActivate = 0x08000000;
    public const int WsExToolWindow = 0x00000080;

    private static readonly Guid TaskbarListClsid = new("56FDF344-FD6D-11D0-958A-006097C9A090");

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

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [ComImport]
    [Guid("602D4995-B13A-429B-A66E-1935E4F44317")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList2
    {
        [PreserveSig] int HrInit();
        [PreserveSig] int AddTab(IntPtr hwnd);
        [PreserveSig] int DeleteTab(IntPtr hwnd);
        [PreserveSig] int ActivateTab(IntPtr hwnd);
        [PreserveSig] int SetActiveAlt(IntPtr hwnd);
        [PreserveSig] int MarkFullscreenWindow(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool fFullscreen);
    }

    public static void ApplyDarkTitleBar(IntPtr hwnd) => ApplyWindows11Chrome(hwnd);

    public static void ApplyWindows11Chrome(IntPtr hwnd, bool isDark = true, Color? borderColor = null)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        int useDark = isDark ? 1 : 0;
        if (DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
        {
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeFallback, ref useDark, sizeof(int));
        }

        int roundPref = DwmwcpRound;
        _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref roundPref, sizeof(int));

        var bc = borderColor ?? Color.FromArgb(0x26, 0x26, 0x26);
        int borderColorRef = (bc.B << 16) | (bc.G << 8) | bc.R;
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

    public static Rectangle GetMonitorBounds(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero)
        {
            var hMon = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (hMon != IntPtr.Zero)
            {
                var info = new MonitorInfo { CbSize = Marshal.SizeOf<MonitorInfo>() };
                if (GetMonitorInfoW(hMon, ref info))
                {
                    return new Rectangle(
                        info.RcMonitor.Left,
                        info.RcMonitor.Top,
                        info.RcMonitor.Right - info.RcMonitor.Left,
                        info.RcMonitor.Bottom - info.RcMonitor.Top);
                }
            }
        }

        return Screen.FromHandle(hwnd).Bounds;
    }

    public static void SetTaskbarFullscreen(IntPtr hwnd, bool isFullscreen)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        object? comObj = null;
        try
        {
            var type = Type.GetTypeFromCLSID(TaskbarListClsid);
            if (type is null)
            {
                return;
            }

            comObj = Activator.CreateInstance(type);
            if (comObj is ITaskbarList2 taskbar)
            {
                _ = taskbar.HrInit();
                _ = taskbar.MarkFullscreenWindow(hwnd, isFullscreen);
            }
        }
        catch
        {
            // Ignore shell COM errors when Explorer is restarting.
        }
        finally
        {
            if (comObj is not null && Marshal.IsComObject(comObj))
            {
                Marshal.ReleaseComObject(comObj);
            }
        }
    }

    public static long EnterBorderlessFullscreen(IntPtr hwnd, Rectangle monitorBounds)
    {
        if (hwnd == IntPtr.Zero)
        {
            return 0;
        }

        var originalStyle = GetWindowStyle(hwnd);
        SetWindowStyle(hwnd, originalStyle & ~FullscreenStrippedStyles);

        int roundPref = DwmwcpDoNotRound;
        _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref roundPref, sizeof(int));

        _ = SetWindowPos(
            hwnd,
            IntPtr.Zero,
            monitorBounds.Left,
            monitorBounds.Top,
            monitorBounds.Width,
            monitorBounds.Height,
            SwpNoOwnerZOrder | SwpFrameChanged | SwpShowWindow);

        SetTaskbarFullscreen(hwnd, true);
        return originalStyle;
    }

    public static void ExitBorderlessFullscreen(IntPtr hwnd, long originalStyle, Rectangle restoreBounds)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        SetTaskbarFullscreen(hwnd, false);

        if (originalStyle != 0)
        {
            SetWindowStyle(hwnd, originalStyle);
        }

        int roundPref = DwmwcpRound;
        _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref roundPref, sizeof(int));

        _ = SetWindowPos(
            hwnd,
            IntPtr.Zero,
            restoreBounds.Left,
            restoreBounds.Top,
            restoreBounds.Width,
            restoreBounds.Height,
            SwpNoZOrder | SwpNoOwnerZOrder | SwpFrameChanged);
    }

    public static bool IsForegroundWindowAnyOf(params IntPtr[] handles)
    {
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero)
        {
            return false;
        }

        foreach (var h in handles)
        {
            if (h != IntPtr.Zero && h == fg)
            {
                return true;
            }
        }
        return false;
    }

    public static void SetProcessAppUserModelId(string appId)
    {
        try
        {
            _ = SetCurrentProcessExplicitAppUserModelID(appId);
        }
        catch
        {
            // Best-effort on older shell environments.
        }
    }

    private static long GetWindowStyle(IntPtr hwnd) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hwnd, GwlStyle).ToInt64() : GetWindowLong32(hwnd, GwlStyle);

    private static void SetWindowStyle(IntPtr hwnd, long style)
    {
        if (IntPtr.Size == 8)
        {
            _ = SetWindowLongPtr64(hwnd, GwlStyle, new IntPtr(style));
        }
        else
        {
            _ = SetWindowLong32(hwnd, GwlStyle, unchecked((int)style));
        }
    }
}
