#nullable disable
using System;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace AuroraDM;

public class TrayIcon : IDisposable
{
    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIM_DELETE = 0x00000002;
    private const uint NIF_MESSAGE = 0x00000001;
    private const uint NIF_ICON = 0x00000002;
    private const uint NIF_TIP = 0x00000004;
    private const uint WM_TRAY = 0x0400 + 100;
    private const uint WM_LBUTTONDBLCLK = 0x0203;
    private const uint WM_RBUTTONUP = 0x0205;
    private const uint WM_COMMAND = 0x0111;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
    }

    private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    private WndProc _wndProc;
    private IntPtr _oldWndProc;
    private IntPtr _hWnd;
    private bool _added;
    private IntPtr _hIcon;
    private Window _window;
    private Action _onRestore;
    private Action _onExit;

    public TrayIcon(Window window, Action onRestore, Action onExit, string iconPath = null)
    {
        _window = window;
        _onRestore = onRestore;
        _onExit = onExit;
        _hWnd = WindowNative.GetWindowHandle(window);
        _wndProc = new WndProc(WndProcImpl);
        _oldWndProc = SetWindowLongPtr(_hWnd, -4, Marshal.GetFunctionPointerForDelegate(_wndProc));
        if (!string.IsNullOrEmpty(iconPath))
        {
            _hIcon = LoadImage(IntPtr.Zero, iconPath, 1 /* IMAGE_ICON */, 0, 0, 0x00000010 | 0x00000040); // LR_LOADFROMFILE | LR_DEFAULTSIZE
        }
    }

    public void Show(string tip)
    {
        if (_added) return;
        NOTIFYICONDATA nid = new NOTIFYICONDATA();
        nid.cbSize = (uint)Marshal.SizeOf(typeof(NOTIFYICONDATA));
        nid.hWnd = _hWnd;
        nid.uID = 1;
        nid.uFlags = NIF_MESSAGE | NIF_TIP;
        if (_hIcon != IntPtr.Zero)
        {
            nid.uFlags |= NIF_ICON;
            nid.hIcon = _hIcon;
        }
        nid.uCallbackMessage = WM_TRAY;
        nid.szTip = tip ?? "Aurora Download Manager";
        Shell_NotifyIcon(NIM_ADD, ref nid);
        _added = true;
    }

    public void Hide()
    {
        if (!_added) return;
        NOTIFYICONDATA nid = new NOTIFYICONDATA();
        nid.cbSize = (uint)Marshal.SizeOf(typeof(NOTIFYICONDATA));
        nid.hWnd = _hWnd;
        nid.uID = 1;
        Shell_NotifyIcon(NIM_DELETE, ref nid);
        _added = false;
    }

    private IntPtr WndProcImpl(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_TRAY && (uint)lParam == WM_LBUTTONDBLCLK)
        {
            _onRestore?.Invoke();
            return IntPtr.Zero;
        }
        if (msg == WM_TRAY && (uint)lParam == WM_RBUTTONUP)
        {
            ShowContextMenu();
            return IntPtr.Zero;
        }
        return CallWindowProc(_oldWndProc, hWnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        IntPtr hMenu = CreatePopupMenu();
        AppendMenu(hMenu, 0, 1, "Open");
        AppendMenu(hMenu, 0, 2, "Exit");
        POINT pt;
        GetCursorPos(out pt);
        SetForegroundWindow(_hWnd);
        uint cmd = TrackPopupMenu(hMenu, 0x0100, pt.x, pt.y, 0, _hWnd, IntPtr.Zero);
        DestroyMenu(hMenu);
        if (cmd == 1) _onRestore?.Invoke();
        else if (cmd == 2) _onExit?.Invoke();
    }

    public void Dispose()
    {
        Hide();
        if (_hIcon != IntPtr.Zero)
        {
            DestroyIcon(_hIcon);
            _hIcon = IntPtr.Zero;
        }
        if (_oldWndProc != IntPtr.Zero)
        {
            SetWindowLongPtr(_hWnd, -4, _oldWndProc);
            _oldWndProc = IntPtr.Zero;
        }
    }

    // P/Invoke
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll")] private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, uint uIDNewItem, string lpNewItem);
    [DllImport("user32.dll")] private static extern uint TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hwnd, IntPtr prcRect);
    [DllImport("user32.dll")] private static extern bool DestroyMenu(IntPtr hMenu);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadImage(IntPtr hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x; public int y; }
}