using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace VanGio
{
    /// <summary>Ghim cửa sổ luôn nằm trên và đổi tiêu đề trên thanh taskbar (chỉ bản build Windows).</summary>
    public static class WinWindow
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetWindowText(IntPtr h, string text);

        static IntPtr hwnd;
        static string lastTitle;

        static IntPtr Handle()
        {
            if (hwnd == IntPtr.Zero) hwnd = FindWindow(null, Application.productName);
            if (hwnd == IntPtr.Zero) hwnd = GetActiveWindow();
            return hwnd;
        }

        public static void SetTopmost(bool on)
        {
            var h = Handle();
            if (h == IntPtr.Zero) return;
            const uint NOSIZE = 0x0001, NOMOVE = 0x0002, NOACTIVATE = 0x0010;
            SetWindowPos(h, new IntPtr(on ? -1 : -2), 0, 0, 0, 0, NOSIZE | NOMOVE | NOACTIVATE);
        }

        public static void SetTitle(string title)
        {
            if (title == lastTitle) return;
            var h = Handle();
            if (h == IntPtr.Zero) return;
            SetWindowText(h, title);
            lastTitle = title;
        }

        public static void Init() => Handle();
#else
        public static void SetTopmost(bool on) { }
        public static void SetTitle(string title) { }
        public static void Init() { }
#endif
    }
}
