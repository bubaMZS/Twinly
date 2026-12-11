using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.Http;
using System.ServiceProcess;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Twinly
{
    /// <summary>Work behind the /api/* calls made by the web UI.</summary>
    static class Api
    {
        public static readonly string PicDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Twinly");
        public static string Gpu = "";
        public static string UpdateVersion = "", UpdateUrl = "";
        // Set at build time by the GitHub workflow (owner/repo).
        public const string Repo = "bubaMZS/Twinly";
        public static string UpdateCheckError = "";

        public static Dictionary<string, object> Ok(params object[] kv)
        {
            var d = new Dictionary<string, object> { ["ok"] = true };
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }
        public static Dictionary<string, object> Fail(string err) => new Dictionary<string, object> { ["ok"] = false, ["error"] = err };

        public static void DetectGpu()
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                    foreach (ManagementObject o in s.Get())
                    {
                        var n = (o["Name"] as string) ?? "";
                        if (Regex.IsMatch(n, "Basic|Remote|Virtual|Parsec|Meta", RegexOptions.IgnoreCase)) continue;
                        Gpu = n.Trim(); break;
                    }
            }
            catch { }
        }

        public static List<object> Files()
        {
            var items = new List<FileInfo>();
            foreach (var d in new[] { Receiver.VideoDir, PicDir })
            {
                try { if (Directory.Exists(d)) items.AddRange(new DirectoryInfo(d).GetFiles().Where(f => Regex.IsMatch(f.Extension, @"^\.(png|mp4|mkv|mov)$", RegexOptions.IgnoreCase))); } catch { }
            }
            var it = CultureInfo.CurrentCulture;
            return items.OrderByDescending(f => f.LastWriteTime).Take(8).Select(f => (object)new Dictionary<string, object>
            {
                ["label"] = Path.GetFileNameWithoutExtension(f.Name),
                ["meta"] = f.Extension.TrimStart('.').ToUpperInvariant() + " · " + Math.Round(f.Length / 1048576.0, 1).ToString(it) + " MB · " + f.LastWriteTime.ToString("g", it),
                ["kind"] = f.Extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ? "shot" : "video",
                ["path"] = f.FullName
            }).ToList();
        }

        public static void Open(Dictionary<string, object> body)
        {
            if (body == null) return;
            if (body.TryGetValue("what", out var w) && (w as string) == "videos")
            {
                Directory.CreateDirectory(Receiver.VideoDir);
                Process.Start("explorer.exe", "\"" + Receiver.VideoDir + "\"");
                return;
            }
            if (body.TryGetValue("file", out var f) && f is string path)
            {
                string full;
                try { full = Path.GetFullPath(path); } catch { return; }
                bool inside = full.StartsWith(Receiver.VideoDir + "\\", StringComparison.OrdinalIgnoreCase) || full.StartsWith(PicDir + "\\", StringComparison.OrdinalIgnoreCase);
                if (inside && File.Exists(full)) Process.Start(new ProcessStartInfo(full) { UseShellExecute = true });
            }
        }

        public static Dictionary<string, object> Screenshot(IntPtr h)
        {
            if (h == IntPtr.Zero) return Fail("Non trovo la finestra dell'iPhone");
            Native.Focus(h);
            Thread.Sleep(350);
            Native.GetClientRect(h, out var r);
            var pt = new Native.POINT();
            Native.ClientToScreen(h, ref pt);
            int w = r.Right - r.Left, hh = r.Bottom - r.Top;
            if (w < 10 || hh < 10) return Fail("La finestra dell'iPhone è ridotta a icona");
            Directory.CreateDirectory(PicDir);
            var file = Path.Combine(PicDir, "Twinly " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png");
            using (var bmp = new Bitmap(w, hh))
            {
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(pt.X, pt.Y, 0, 0, bmp.Size);
                bmp.Save(file, ImageFormat.Png);
            }
            return Ok("file", file);
        }

        static Dictionary<string, object> Check(bool ok, string detail, string arg = null)
        {
            var d = new Dictionary<string, object> { ["ok"] = ok, ["detail"] = detail };
            if (arg != null) d["arg"] = arg;
            return d;
        }

        /// <summary>The five checks of the Diagnostics page. Runs off the UI thread.</summary>
        public static Dictionary<string, object> Diag(Receiver rx)
        {
            // each check stands alone: one failing check must not hide the others
            Func<string, Func<Dictionary<string, object>>, Dictionary<string, object>> safe = (what, f) =>
            {
                try { return f(); } catch (Exception ex) { Log.Write("diag " + what, ex); return Check(false, "Errore"); }
            };
            var c = new List<object>
            {
                safe("uxplay", () => rx.Exe != null ? (rx.Version.Length > 0 ? Check(true, "v{x}", rx.Version) : Check(true, "Trovato")) : Check(false, "Non trovato")),
                safe("bonjour", () =>
                {
                    var svc = ServiceController.GetServices().FirstOrDefault(x => x.ServiceName == "Bonjour Service");
                    return svc == null ? Check(false, "Non installato") : svc.Status == ServiceControllerStatus.Running ? Check(true, "In esecuzione") : Check(false, "Installato ma fermo");
                }),
                safe("firewall", () => FirewallOk() ? Check(true, "Reti private") : Check(false, "Regole mancanti")),
                safe("network", NetworkCheck),
                safe("gpu", () => { if (Gpu.Length == 0) DetectGpu(); return Gpu.Length > 0 ? Check(true, "{x}", Gpu) : Check(false, "Non rilevata"); }),
            };
            return Ok("checks", c);
        }

        static bool FirewallOk()
        {
            try
            {
                dynamic pol = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2"));
                int n = 0;
                foreach (dynamic rule in pol.Rules)
                {
                    string name = rule.Name;
                    if (name != null && name.StartsWith("Twinly UxPlay") && (bool)rule.Enabled) n++;
                }
                return n >= 2;
            }
            catch { return false; }
        }

        /// <summary>Network category of the physical adapter that leads to the router (ignores Hamachi, VPNs, virtual adapters).</summary>
        static Dictionary<string, object> NetworkCheck()
        {
            // 1) physical adapters with a gateway; 2) any adapter with a gateway (USB tethering, odd drivers, Hyper-V host); 3) any profile at all
            const string ps = "$bad='Hamachi|VPN|TAP|Wintun|ZeroTier|Tailscale|Loopback';" +
                              "$p=@(Get-NetAdapter -Physical -EA 0|?{$_.Status -eq 'Up' -and $_.InterfaceDescription -notmatch $bad}|%{$_.ifIndex});" +
                              "$g=@(Get-NetIPConfiguration -EA 0|?{$_.IPv4DefaultGateway -and ($p -contains $_.InterfaceIndex)}|%{$_.InterfaceIndex});" +
                              "if(-not $g){$g=@(Get-NetIPConfiguration -EA 0|?{$_.IPv4DefaultGateway -and $_.InterfaceDescription -notmatch $bad}|%{$_.InterfaceIndex})};" +
                              "$r=@(Get-NetConnectionProfile -EA 0|?{$g -contains $_.InterfaceIndex});" +
                              "if(-not $r){$r=@(Get-NetConnectionProfile -EA 0|?{$_.IPv4Connectivity -ne 'Disconnected' -and $_.InterfaceAlias -notmatch $bad})};" +
                              "$r|%{\"$($_.NetworkCategory)|$($_.InterfaceAlias)\"}";
            try
            {
                var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + ps.Replace("\"", "\\\"") + "\"")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using (var p = Process.Start(psi))
                {
                    var outp = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(8000)) { try { p.Kill(); } catch { } }
                    var lines = outp.Result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('|')).Where(x => x.Length == 2).ToList();
                    if (lines.Count == 0) { Log.Write("network check: no profile found"); return Check(true, "Non verificabile"); }
                    var pub = lines.FirstOrDefault(x => x[0] == "Public");
                    if (pub != null) return Check(false, "{x} è Pubblica", pub[1]);
                    return Check(true, "{x}", lines[0][1]);
                }
            }
            catch (Exception ex) { Log.Write("network check", ex); return Check(true, "Non verificabile"); }
        }

        public static string UpdateAsset = "";
        public static int UpdateProgress = -1;   // -1 idle, 0..100 downloading, 101 starting the installer
        public static string UpdateError = "";

        static Version Norm(Version v) => new Version(v.Major, v.Minor, Math.Max(0, v.Build));

        public static async Task CheckForUpdate()
        {
            UpdateCheckError = "";
            try
            {
                System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
                using (var http = new HttpClient())
                {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("Twinly");
                    http.Timeout = TimeSpan.FromSeconds(15);
                    var json = await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/releases/latest");
                    var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([^\"]+)\"").Groups[1].Value;
                    var url = Regex.Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+/releases/tag/[^\"]+)\"").Groups[1].Value;
                    var asset = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+Twinly-Setup[^\"]*\\.exe)\"").Groups[1].Value;
                    if (Version.TryParse(tag, out var latest) && Norm(latest) > Norm(typeof(Api).Assembly.GetName().Version))
                    {
                        UpdateVersion = tag;
                        UpdateAsset = asset.Length > 0 ? asset : "https://github.com/" + Repo + "/releases/download/v" + tag + "/Twinly-Setup-" + tag + ".exe";
                        UpdateUrl = url.Length > 0 ? url : "https://github.com/" + Repo + "/releases/latest";
                    }
                }
            }
            catch (Exception ex) { UpdateCheckError = ex.GetBaseException().Message; Log.Write("update check", ex); }
        }

        /// <summary>Downloads the new installer; returns its path, or null (UpdateError says why).</summary>
        public static async Task<string> DownloadUpdate()
        {
            UpdateError = "";
            if (UpdateAsset.Length == 0) { UpdateError = "Download non riuscito"; return null; }
            var file = Path.Combine(Path.GetTempPath(), "Twinly-Setup-" + UpdateVersion + ".exe");
            try
            {
                UpdateProgress = 0;
                using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) })
                {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("Twinly");
                    using (var resp = await http.GetAsync(UpdateAsset, HttpCompletionOption.ResponseHeadersRead))
                    {
                        resp.EnsureSuccessStatusCode();
                        long total = resp.Content.Headers.ContentLength ?? 0, done = 0;
                        using (var src = await resp.Content.ReadAsStreamAsync())
                        using (var dst = File.Create(file))
                        {
                            var buf = new byte[81920]; int n;
                            while ((n = await src.ReadAsync(buf, 0, buf.Length)) > 0)
                            {
                                await dst.WriteAsync(buf, 0, n); done += n;
                                if (total > 0) UpdateProgress = (int)Math.Min(99, done * 100 / total);
                            }
                        }
                        if (total > 0 && new FileInfo(file).Length != total) throw new IOException("incomplete download");
                    }
                }
                UpdateProgress = 100;
                return file;
            }
            catch (Exception ex)
            {
                Log.Write("update download", ex);
                UpdateError = "Download non riuscito"; UpdateProgress = -1;
                try { File.Delete(file); } catch { }
                return null;
            }
        }
    }
}
