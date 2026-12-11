using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Twinly
{
    /// <summary>Runs and watches uxplay.exe (the AirPlay engine shipped with Twinly).</summary>
    class Receiver
    {
        public string Exe { get; private set; }
        public string Version { get; private set; } = "";
        public bool SupportsPin { get; private set; }
        public bool SupportsMp4 { get; private set; }
        public bool SupportsVsync { get; private set; }
        public bool SupportsVd { get; private set; }
        public DateTime LiveSince { get; private set; }

        // GPU (D3D11) H.264 decoding: tried once; if UxPlay dies right away with it, Twinly falls back to the default decoder
        bool hwTried, hwBroken = File.Exists(NoHwFlag);
        static readonly string NoHwFlag = Path.Combine(Path.GetDirectoryName(Log.FilePath), "nohw.flag");
        Settings lastSettings;

        public string Power { get; private set; } = "off"; // off | starting | listening | live
        public string Error { get; private set; } = "";
        public event Action<string, string> PowerChanged; // (old, new)

        Process proc;
        DateTime startedAt;
        string runKey = "";
        bool recRun;
        int liveHits, idleHits;
        readonly LinkedList<string> log = new LinkedList<string>();
        readonly object logLock = new object();

        public static readonly string VideoDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Twinly");

        public Receiver() { Locate(); }

        public void Locate()
        {
            Exe = FindUxPlay();
            Version = ""; SupportsPin = false; SupportsMp4 = false;
            if (Exe == null) return;
            try
            {
                var psi = new ProcessStartInfo(Exe, "-h")
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(Exe)
                };
                using (var p = Process.Start(psi))
                {
                    var o = p.StandardOutput.ReadToEndAsync();
                    var e = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(5000)) { try { p.Kill(); } catch { } }
                    string txt = "";
                    try { txt = o.Result + "\n" + e.Result; } catch { }
                    SupportsPin = Regex.IsMatch(txt, @"(?m)^\s*-pin\b");
                    SupportsMp4 = Regex.IsMatch(txt, @"(?m)^\s*-mp4\b");
                    SupportsVsync = Regex.IsMatch(txt, @"(?m)^\s*-vsync\b");
                    SupportsVd = Regex.IsMatch(txt, @"(?m)^\s*-vd\b");
                    var m = Regex.Match(txt, @"UxPlay\s+v?(\d+\.\d+(\.\d+)?)");
                    if (m.Success) Version = m.Groups[1].Value;
                }
            }
            catch { }
        }

        static string FindUxPlay()
        {
            // 1) the copy shipped with Twinly
            var engine = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engine");
            var hit = Search(engine, 6);
            if (hit != null) return hit;
            // 2) a UxPlay the user installed separately
            foreach (var r in new[] {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs") })
            {
                if (string.IsNullOrEmpty(r)) continue;
                foreach (var dir in SafeDirs(r).Where(x => x.IndexOf("uxplay", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    hit = Search(dir, 5);
                    if (hit != null) return hit;
                }
            }
            return null;
        }
        static IEnumerable<string> SafeDirs(string d) { try { return Directory.GetDirectories(d); } catch { return new string[0]; } }
        static string Search(string dir, int depth)
        {
            if (depth < 0 || !Directory.Exists(dir)) return null;
            var f = Path.Combine(dir, "uxplay.exe");
            if (File.Exists(f)) return f;
            foreach (var sub in SafeDirs(dir)) { var h = Search(sub, depth - 1); if (h != null) return h; }
            return null;
        }

        void SetPower(string p)
        {
            if (p == Power) return;
            var old = Power; Power = p;
            PowerChanged?.Invoke(old, p);
        }

        public bool Running => proc != null && !proc.HasExited;

        /// <summary>Returns null on success, otherwise an error key the UI translates.</summary>
        public string Start(Settings s)
        {
            if (Running) return null;
            if (Exe == null || !File.Exists(Exe)) Locate();
            if (Exe == null) return "UxPlay non trovato: reinstalla Twinly";
            if (Process.GetProcessesByName("uxplay").Length > 0) return "C'è già un altro UxPlay acceso: chiudilo e riprova";

            string size = s.Res == "720p" ? "1280x720" : s.Res == "1440p" ? "2560x1440" : "1920x1080";
            var a = $"-n \"{s.Name}\" -nh -s {size} -fps {s.Fps}";
            if (s.Full) a += " -fs";
            if (s.LowLatency && SupportsVsync) a += " -vsync no";   // play frames as they arrive instead of waiting on timestamps
            hwTried = !hwBroken && SupportsVd && HasPlugin("libgstd3d11.dll");
            if (hwTried) a += " -vd d3d11h264dec";                 // decode on the graphics card
            lastSettings = s;
            if (!s.Audio) a += " -as 0";
            else { var sink = AudioSink(); if (sink != null) a += " -as " + sink; }
            if (s.Pin && SupportsPin && s.PinCode.Length > 0) a += " -pin " + s.PinCode;
            recRun = false;   // recording is done by Twinly's Recorder, for every engine version
            var psi = new ProcessStartInfo(Exe, a)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(Exe)
            };
            lock (logLock)
            {
                log.Clear();
                try { Directory.CreateDirectory(Path.GetDirectoryName(EngineLog)); File.WriteAllText(EngineLog, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + "uxplay " + a + "\r\n"); } catch { }
            }
            try
            {
                proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                proc.OutputDataReceived += (o, e) => AddLog(e.Data);
                proc.ErrorDataReceived += (o, e) => AddLog(e.Data);
                proc.Start();
                proc.BeginOutputReadLine(); proc.BeginErrorReadLine();
            }
            catch { proc = null; return "Avvio di UxPlay non riuscito"; }
            startedAt = DateTime.Now; runKey = s.ReceiverKey; Error = ""; liveHits = idleHits = 0; sawTcp = false; Remote = "";
            SetPower("starting");
            return null;
        }

        void AddLog(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            lock (logLock)
            {
                log.AddLast(line.Trim()); while (log.Count > 30) log.RemoveFirst();
                try { if (new FileInfo(EngineLog).Exists && new FileInfo(EngineLog).Length < 1_000_000) File.AppendAllText(EngineLog, DateTime.Now.ToString("HH:mm:ss ") + line.Trim() + "\r\n"); } catch { }
            }
        }

        /// <summary>UxPlay's own output for the current session, for troubleshooting.</summary>
        public static readonly string EngineLog = Path.Combine(Path.GetDirectoryName(Log.FilePath), "uxplay-log.txt");

        /// <summary>
        /// Pick the Windows audio output explicitly: GStreamer's automatic choice can end up on a sink that plays
        /// nothing. WASAPI (the modern Windows audio API, default output device) first, DirectSound as fallback.
        /// </summary>
        bool HasPlugin(string dll)
        {
            try { return File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Exe)), "lib", "gstreamer-1.0", dll)); }
            catch { return false; }
        }

        string AudioSink()
        {
            try
            {
                var root = Path.GetDirectoryName(Path.GetDirectoryName(Exe)); // ...\_internal
                var plugins = Path.Combine(root, "lib", "gstreamer-1.0");
                if (!Directory.Exists(plugins)) return null;
                if (File.Exists(Path.Combine(plugins, "libgstwasapi.dll"))) return "wasapisink";
                if (File.Exists(Path.Combine(plugins, "libgstdirectsound.dll"))) return "directsoundsink";
            }
            catch { }
            return null;
        }

        public void Stop()
        {
            var p = proc; proc = null;
            if (p != null) { try { if (!p.HasExited) { p.Kill(); p.WaitForExit(3000); } } catch { } try { p.Dispose(); } catch { } }
            Error = "";
            SetPower("off");
        }

        /// <summary>Restart if receiver-related settings changed while running.</summary>
        public void Apply(Settings s)
        {
            if (Running && s.ReceiverKey != runKey) { Stop(); Start(s); }
        }

        /// <summary>Called about twice a second from the UI thread.</summary>
        public void Tick(Action onLive)
        {
            if (proc == null) return;
            if (proc.HasExited && hwTried && !hwBroken && (DateTime.Now - startedAt).TotalSeconds < 8 && lastSettings != null)
            {
                // the GPU decoder didn't work on this PC: start again with the default one
                hwBroken = true;
                Log.Write("UxPlay exited right after starting with the GPU decoder; retrying without it");
                try { proc.Dispose(); } catch { }
                proc = null;
                SetPower("off");
                Start(lastSettings);
                return;
            }
            if (proc.HasExited)
            {
                string last;
                lock (logLock) last = log.LastOrDefault(l => l.Length > 0) ?? "si è chiuso da solo";
                if (last.Length > 140) last = last.Substring(0, 140) + "…";
                Error = last;
                try { proc.Dispose(); } catch { }
                proc = null;
                SetPower("off");
                return;
            }
            if (Power == "starting" && (DateTime.Now - startedAt).TotalSeconds > 1.5) SetPower("listening");
            if (Power == "starting") return;
            // Connected = UxPlay holds a TCP connection to another device (IPv4 or IPv6; any uxplay process, in case
            // the engine hands work to a child). The video window appearing counts too, for PCs where the table read fails.
            var remotes = new List<string>();
            foreach (var pid in EnginePids()) remotes.AddRange(Native.RemoteAddresses(pid));
            if (remotes.Count > 0) sawTcp = true;
            bool connected = remotes.Count > 0 || (!sawTcp && VideoWindowVisible());
            if (connected) { liveHits++; idleHits = 0; Remote = remotes.FirstOrDefault() ?? Remote; } else { idleHits++; liveHits = 0; }
            // connected, but no picture after 7 s with the GPU decoder: this PC can't decode on the graphics card.
            // Remember that and restart with the standard decoder; the iPhone just has to connect again.
            if (Power == "live" && hwTried && !hwBroken && lastSettings != null && (DateTime.Now - LiveSince).TotalSeconds > 7 && !VideoWindowVisible())
            {
                hwBroken = true;
                try { File.WriteAllText(NoHwFlag, "GPU decoding off: no video window after connecting"); } catch { }
                Log.Write("connected but no video window with the GPU decoder; restarting without it");
                Restart();
                return;
            }
            if (Power == "listening" && liveHits >= 2) { LiveSince = DateTime.Now; SetPower("live"); onLive?.Invoke(); }
            else if (Power == "live" && idleHits >= 4) { SetPower("listening"); Remote = ""; }
        }

        public int Pid { get { try { return Running ? proc.Id : 0; } catch { return 0; } } }

        /// <summary>Address of the connected iPhone, empty when none.</summary>
        public string Remote { get; private set; } = "";
        bool sawTcp;

        IEnumerable<int> EnginePids()
        {
            var ids = new List<int>();
            try { if (Running) ids.Add(proc.Id); } catch { }
            foreach (var p in Process.GetProcessesByName("uxplay")) { try { if (!ids.Contains(p.Id)) ids.Add(p.Id); } catch { } finally { p.Dispose(); } }
            return ids;
        }

        bool VideoWindowVisible()
        {
            var h = Window;
            return h != IntPtr.Zero && Native.IsWindowVisible(h);
        }

        /// <summary>Disconnect the iPhone but keep the receiver available.</summary>
        public void Restart()
        {
            var s = lastSettings;
            Stop();
            if (s != null) Start(s);
        }

        public IntPtr Window
        {
            get
            {
                try { if (Running) { proc.Refresh(); return proc.MainWindowHandle; } } catch { }
                return IntPtr.Zero;
            }
        }
    }
}
