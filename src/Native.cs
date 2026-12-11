using System;
using System.Collections.Generic;
using System.Net;
using System.Runtime.InteropServices;

namespace Riflesso
{
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern uint GetExtendedTcpTable(IntPtr table, ref int size, bool order, int af, int tableClass, uint reserved);

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        struct TcpRow { public uint state, localAddr, localPort, remoteAddr, remotePort, owningPid; }

        public static bool Focus(IntPtr h)
        {
            if (h == IntPtr.Zero) return false;
            if (IsIconic(h)) ShowWindow(h, 9);
            return SetForegroundWindow(h);
        }

        /// <summary>Dark title bar whose color matches the app background (Windows 10 20H1+ / Windows 11).</summary>
        public static void StyleTitleBar(IntPtr h, bool dark, int bgrColor)
        {
            try
            {
                int on = dark ? 1 : 0;
                DwmSetWindowAttribute(h, 20, ref on, 4);           // DWMWA_USE_IMMERSIVE_DARK_MODE
                DwmSetWindowAttribute(h, 35, ref bgrColor, 4);     // DWMWA_CAPTION_COLOR (Windows 11)
            }
            catch { }
        }

        /// <summary>Number of established IPv4 TCP connections owned by a process, not counting loopback.</summary>
        public static int EstablishedConnections(int pid)
        {
            int size = 0;
            GetExtendedTcpTable(IntPtr.Zero, ref size, false, 2, 5, 0); // AF_INET, TCP_TABLE_OWNER_PID_ALL
            IntPtr buf = Marshal.AllocHGlobal(size);
            try
            {
                if (GetExtendedTcpTable(buf, ref size, false, 2, 5, 0) != 0) return 0;
                int n = Marshal.ReadInt32(buf);
                int rowSize = Marshal.SizeOf(typeof(TcpRow));
                IntPtr p = buf + 4;
                int count = 0;
                for (int i = 0; i < n; i++, p += rowSize)
                {
                    var r = (TcpRow)Marshal.PtrToStructure(p, typeof(TcpRow));
                    if (r.owningPid != pid || r.state != 5) continue; // 5 = ESTABLISHED
                    if ((r.remoteAddr & 0xFF) == 127) continue;        // loopback
                    count++;
                }
                return count;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
    }
}
