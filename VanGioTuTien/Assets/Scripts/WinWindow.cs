using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace VanGio
{
    /// <summary>Ghim cửa sổ luôn nằm trên và đổi tiêu đề trên thanh taskbar (chỉ bản build Windows).</summary>
    public static class WinWindow
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetWindowText(IntPtr h, string text);

        static IntPtr hwnd;
        static uint myPid;
        static string lastTitle;

        [AOT.MonoPInvokeCallback(typeof(EnumProc))]
        static bool OnWindow(IntPtr h, IntPtr l)
        {
            GetWindowThreadProcessId(h, out uint pid);
            if (pid != myPid) return true;
            var sb = new StringBuilder(64);
            GetClassName(h, sb, sb.Capacity);
            if (sb.ToString() != "UnityWndClass") return true;
            hwnd = h;
            return false;
        }

        static IntPtr Handle()
        {
            if (hwnd != IntPtr.Zero && IsWindow(hwnd)) return hwnd;
            hwnd = IntPtr.Zero;
            myPid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            EnumWindows(OnWindow, IntPtr.Zero);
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
            if (SetWindowText(h, title)) lastTitle = title;
        }

        public static void Init() => Handle();
#else
        public static void SetTopmost(bool on) { }
        public static void SetTitle(string title) { }
        public static void Init() { }
#endif
    }
}
