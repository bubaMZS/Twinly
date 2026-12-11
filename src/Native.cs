using System;
using System.Collections.Generic;
using System.Net;
using System.Runtime.InteropServices;

namespace Twinly
{
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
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

        /// <summary>
        /// Remote addresses of the established TCP connections owned by a process (IPv4 and IPv6), loopback excluded.
        /// iPhones often connect over IPv6, so both tables are read.
        /// </summary>
        public static List<string> RemoteAddresses(int pid)
        {
            var list = new List<string>();
            // IPv4: MIB_TCPROW_OWNER_PID = state, localAddr, localPort, remoteAddr, remotePort, pid (6 x 4 bytes)
            foreach (var row in Rows(2, 24))
            {
                if (BitConverter.ToInt32(row, 20) != pid || BitConverter.ToInt32(row, 0) != 5) continue; // 5 = ESTABLISHED
                if (row[12] == 127) continue;
                list.Add(new IPAddress(new[] { row[12], row[13], row[14], row[15] }).ToString());
            }
            // IPv6: MIB_TCP6ROW_OWNER_PID = localAddr[16], localScope, localPort, remoteAddr[16], remoteScope, remotePort, state, pid
            foreach (var row in Rows(23, 56))
            {
                if (BitConverter.ToInt32(row, 52) != pid || BitConverter.ToInt32(row, 48) != 5) continue;
                var bytes = new byte[16]; Array.Copy(row, 24, bytes, 0, 16);
                var ip = new IPAddress(bytes);
                if (IPAddress.IsLoopback(ip) || (ip.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(ip.MapToIPv4()))) continue;
                list.Add(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString());
            }
            return list;
        }

        static IEnumerable<byte[]> Rows(int family, int rowSize)
        {
            int size = 0;
            GetExtendedTcpTable(IntPtr.Zero, ref size, false, family, 5, 0); // TCP_TABLE_OWNER_PID_ALL
            if (size <= 0) yield break;
            IntPtr buf = Marshal.AllocHGlobal(size);
            try
            {
                if (GetExtendedTcpTable(buf, ref size, false, family, 5, 0) != 0) yield break;
                int n = Marshal.ReadInt32(buf);
                // rows start after the 4-byte count, aligned to 4
                for (int i = 0; i < n; i++)
                {
                    var row = new byte[rowSize];
                    Marshal.Copy(buf + 4 + i * rowSize, row, 0, rowSize);
                    yield return row;
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
    }
}
