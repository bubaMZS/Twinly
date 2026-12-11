using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Twinly
{
    /// <summary>
    /// Records the iPhone window to MP4: FFmpeg grabs the window's area of the screen, LoopbackAudio records
    /// UxPlay's sound, and both are joined when recording stops. If the window changes size (the iPhone was rotated)
    /// a new piece starts; pieces are scaled to one size at the end.
    /// </summary>
    sealed class Recorder
    {
        public static string Ffmpeg => FindFfmpeg();
        public bool Recording => session != null;
        public bool Saving { get; private set; }
        public string LastFile { get; private set; } = "";
        public string Error { get; private set; } = "";

        class Piece { public Process Proc; public string File; public Rectangle Area; }
        class Session { public string Dir, Name; public List<Piece> Pieces = new List<Piece>(); public LoopbackAudio Audio; public string Wav; public DateTime Started; }
        Session session;
        static volatile string encoder;

        static string FindFfmpeg()
        {
            var own = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "ffmpeg.exe");
            if (File.Exists(own)) return own;
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                try { var f = Path.Combine(dir.Trim().Trim('"'), "ffmpeg.exe"); if (dir.Trim().Length > 0 && File.Exists(f)) return f; } catch { }
            }
            return null;
        }

        /// <summary>Called every second: starts or stops recording to match "record sessions" and the connection.</summary>
        public void Sync(bool want, IntPtr window, int pid)
        {
            try
            {
                if (want && session == null && !Saving && window != IntPtr.Zero && Ffmpeg != null) Begin(window, pid);
                else if (!want && session != null) End();
                else if (session != null && window != IntPtr.Zero)
                {
                    var area = Area(window);
                    var cur = session.Pieces.LastOrDefault();
                    bool died = cur == null || cur.Proc.HasExited;
                    if (!area.IsEmpty && (died || area.Size != cur.Area.Size || area.Location != cur.Area.Location)) { if (!died) StopPiece(cur); StartPiece(area); }
                }
            }
            catch (Exception ex) { Error = ex.Message; Log.Write("recorder", ex); }
        }

        void Begin(IntPtr window, int pid)
        {
            var area = Area(window);
            if (area.IsEmpty) return;
            Error = "";
            Directory.CreateDirectory(Receiver.VideoDir);
            var tmp = Path.Combine(Path.GetTempPath(), "Twinly-rec-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(tmp);
            session = new Session { Dir = tmp, Name = "iPhone " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"), Started = DateTime.Now, Wav = Path.Combine(tmp, "audio.wav") };
            session.Audio = new LoopbackAudio(pid, session.Wav);
            session.Audio.Start();
            StartPiece(area);
            Log.Write("recording started " + area);
        }

        void StartPiece(Rectangle area)
        {
            var file = Path.Combine(session.Dir, "part" + session.Pieces.Count + ".mkv");
            var enc = Encoder();
            // grab exactly the window's area; even sizes for the H.264 encoder
            var args = "-hide_banner -loglevel error -y -f gdigrab -framerate 30 -draw_mouse 0 " +
                       $"-offset_x {area.X} -offset_y {area.Y} -video_size {area.Width}x{area.Height} -i desktop " +
                       "-vf \"scale=trunc(iw/2)*2:trunc(ih/2)*2,format=yuv420p\" " + enc + " \"" + file + "\"";
            var psi = new ProcessStartInfo(Ffmpeg, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true };
            psi.EnvironmentVariables["__COMPAT_LAYER"] = "HighDpiAware";   // screen coordinates in real pixels, like Twinly's
            var p = Process.Start(psi);
            p.ErrorDataReceived += (o, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Log.Write("ffmpeg: " + e.Data); };
            p.BeginErrorReadLine();
            session.Pieces.Add(new Piece { Proc = p, File = file, Area = area });
        }

        static void StopPiece(Piece piece)
        {
            try
            {
                if (!piece.Proc.HasExited) { piece.Proc.StandardInput.Write("q"); piece.Proc.StandardInput.Flush(); }
                if (!piece.Proc.WaitForExit(8000)) piece.Proc.Kill();
            }
            catch { try { piece.Proc.Kill(); } catch { } }
        }

        void End()
        {
            var s = session; session = null;
            Saving = true;
            foreach (var p in s.Pieces) StopPiece(p);
            s.Audio.Stop();
            Task.Run(() =>
            {
                try { LastFile = Finish(s); Log.Write("recording saved " + LastFile + (s.Audio.ProcessOnly ? "" : " (audio: whole PC)")); }
                catch (Exception ex) { Error = "Registrazione non salvata"; Log.Write("recording finish", ex); }
                finally { Saving = false; try { Directory.Delete(s.Dir, true); } catch { } }
            });
        }

        /// <summary>Stop now and wait for the file (used when Twinly closes).</summary>
        public void Shutdown()
        {
            if (session != null) End();
            for (int i = 0; i < 300 && Saving; i++) System.Threading.Thread.Sleep(100);
        }

        static string Finish(Session s)
        {
            var parts = s.Pieces.Where(p => File.Exists(p.File) && new FileInfo(p.File).Length > 2048).ToList();
            if (parts.Count == 0) throw new IOException("no video was captured");
            bool audio = File.Exists(s.Wav) && new FileInfo(s.Wav).Length > 4096;
            var outFile = Path.Combine(Receiver.VideoDir, s.Name + ".mp4");
            var a = "-hide_banner -loglevel error -y ";
            foreach (var p in parts) a += "-i \"" + p.File + "\" ";
            if (audio) a += "-i \"" + s.Wav + "\" ";
            string v;
            if (parts.Count == 1) { v = "-map 0:v -c:v copy "; }
            else
            {
                // rotated mid-session: fit every piece into the largest size, then join them
                int W = parts.Max(p => p.Area.Width) / 2 * 2, H = parts.Max(p => p.Area.Height) / 2 * 2;
                var f = "";
                for (int i = 0; i < parts.Count; i++) f += $"[{i}:v]scale={W}:{H}:force_original_aspect_ratio=decrease,pad={W}:{H}:(ow-iw)/2:(oh-ih)/2,setsar=1,fps=30[v{i}];";
                for (int i = 0; i < parts.Count; i++) f += $"[v{i}]";
                f += $"concat=n={parts.Count}:v=1:a=0[v]";
                v = "-filter_complex \"" + f + "\" -map \"[v]\" " + Encoder() + " ";
            }
            a += v;
            if (audio) a += $"-map {parts.Count}:a -c:a aac -b:a 160k -shortest ";
            a += "-movflags +faststart \"" + outFile + "\"";
            Run(Ffmpeg, a, 600000);
            if (!File.Exists(outFile)) throw new IOException("ffmpeg produced no file");
            return outFile;
        }

        static Rectangle Area(IntPtr h)
        {
            if (!Native.GetClientRect(h, out var r)) return Rectangle.Empty;
            var p = new Native.POINT();
            if (!Native.ClientToScreen(h, ref p)) return Rectangle.Empty;
            int w = (r.Right - r.Left) / 2 * 2, hh = (r.Bottom - r.Top) / 2 * 2;
            return w < 64 || hh < 64 ? Rectangle.Empty : new Rectangle(p.X, p.Y, w, hh);
        }

        /// <summary>The fastest H.264 encoder this PC has: AMD, NVIDIA or Intel graphics, else the processor.</summary>
        /// <summary>Pick the encoder in the background at start-up, so the first recording starts at once.</summary>
        public static void Warm() { if (Ffmpeg != null) Task.Run(() => Encoder()); }

        static string Encoder()
        {
            if (encoder != null) return encoder;
            var options = new[]
            {
                ("h264_amf", "-c:v h264_amf -quality speed -rc cqp -qp_i 20 -qp_p 22"),
                ("h264_nvenc", "-c:v h264_nvenc -preset p4 -cq 22"),
                ("h264_qsv", "-c:v h264_qsv -global_quality 22"),
            };
            foreach (var (name, args) in options)
            {
                if (Run(Ffmpeg, "-hide_banner -loglevel error -f lavfi -i color=c=black:s=320x240:d=0.2 -frames:v 3 -c:v " + name + " -f null -", 15000) == 0)
                { encoder = args; Log.Write("recording encoder: " + name); return encoder; }
            }
            encoder = "-c:v libx264 -preset veryfast -crf 22";
            Log.Write("recording encoder: libx264");
            return encoder;
        }

        static int Run(string exe, string args, int timeoutMs)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true }))
                {
                    var err = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } return -1; }
                    if (p.ExitCode != 0 && err.Wait(1000) && err.Result.Length > 0) Log.Write("ffmpeg " + p.ExitCode + ": " + err.Result.Trim());
                    return p.ExitCode;
                }
            }
            catch (Exception ex) { Log.Write("ffmpeg run", ex); return -1; }
        }
    }
}
