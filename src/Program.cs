using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Riflesso
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool autostart = args.Any(a => a.Equals("--autostart", StringComparison.OrdinalIgnoreCase));
            using (var mutex = new Mutex(true, @"Local\Riflesso.SingleInstance", out bool first))
            using (var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Riflesso.Show"))
            {
                if (!first)
                {
                    // Riflesso is already running: bring its window up (unless this is the Windows autostart) and leave.
                    if (!autostart) showSignal.Set();
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var form = new MainForm(autostart);
                var listener = new Thread(() =>
                {
                    try { while (true) { showSignal.WaitOne(); form.ShowApp(); } }
                    catch { }
                }) { IsBackground = true };
                listener.Start();
                Application.Run(form);
            }
        }
    }
}
