#nullable disable
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace LocalIDM;

// Small Win32 clipboard helper for text. WinRT Clipboard can fail fast in a
// packaged desktop app, so the plain user32 calls are used instead.
internal static class NativeClipboard
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);
    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();
    [DllImport("user32.dll")]
    private static extern bool EmptyClipboard();
    [DllImport("user32.dll")]
    private static extern IntPtr GetClipboardData(uint uFormat);
    [DllImport("user32.dll")]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);
    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalLock(IntPtr hMem);
    [DllImport("kernel32.dll")]
    private static extern bool GlobalUnlock(IntPtr hMem);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);
    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalFree(IntPtr hMem);

    private const uint CF_UNICODETEXT = 13;
    private const uint GMEM_MOVEABLE = 0x0002;

    public static string GetText()
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            if (!OpenClipboard(IntPtr.Zero))
            {
                Thread.Sleep(20);
                continue;
            }
            try
            {
                IntPtr h = GetClipboardData(CF_UNICODETEXT);
                if (h == IntPtr.Zero) return "";
                IntPtr p = GlobalLock(h);
                if (p == IntPtr.Zero) return "";
                try
                {
                    return Marshal.PtrToStringUni(p) ?? "";
                }
                finally
                {
                    GlobalUnlock(h);
                }
            }
            finally
            {
                CloseClipboard();
            }
        }
        return "";
    }

    public static void SetText(string text)
    {
        text = text ?? "";
        for (int attempt = 0; attempt < 5; attempt++)
        {
            if (!OpenClipboard(IntPtr.Zero))
            {
                Thread.Sleep(20);
                continue;
            }
            try
            {
                EmptyClipboard();
                int bytes = (text.Length + 1) * 2;
                IntPtr h = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)bytes);
                if (h == IntPtr.Zero) return;
                IntPtr p = GlobalLock(h);
                if (p == IntPtr.Zero)
                {
                    GlobalFree(h);
                    return;
                }
                try
                {
                    Marshal.Copy(text.ToCharArray(), 0, p, text.Length);
                    Marshal.WriteInt16(p, text.Length * 2, 0);
                }
                finally
                {
                    GlobalUnlock(h);
                }
                if (SetClipboardData(CF_UNICODETEXT, h) == IntPtr.Zero) GlobalFree(h);
                return;
            }
            finally
            {
                CloseClipboard();
            }
        }
    }
}
