using System;
using System.IO;

namespace Twinly
{
    /// <summary>Errors go to %LOCALAPPDATA%\Twinly\log.txt (kept under ~200 KB) so problems on a user's PC can be diagnosed.</summary>
    static class Log
    {
        static readonly object gate = new object();
        public static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Twinly", "log.txt");

        public static void Write(string what, Exception ex = null)
        {
            try
            {
                lock (gate)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 200_000) File.Delete(FilePath);
                    File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + what + (ex != null ? "\r\n    " + ex.ToString().Replace("\n", "\n    ") : "") + "\r\n");
                }
            }
            catch { }
        }
    }
}
