using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace Twinly
{
    class MainForm : Form
    {
        const string Host = "twinly.app";
        readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(11, 31, 22) };
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ToolStripMenuItem miOpen = new ToolStripMenuItem(), miToggle = new ToolStripMenuItem(), miQuit = new ToolStripMenuItem();
        readonly Timer timer = new Timer { Interval = 500 };
        readonly Receiver rx = new Receiver();
        Overlay overlay;
        readonly Recorder recorder = new Recorder();
        bool? recOverride;   // record button on the on-screen controls: overrides "record sessions" for this session only
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        Settings settings = Settings.Load();
        readonly bool autostart;
        bool quitting, trayHintShown, shownOnce;

        public MainForm(bool autostart)
        {
            this.autostart = autostart;
            Strings.Lang = settings.Lang;
            Text = "Twinly";
            Icon = LoadIcon();
            ClientSize = new Size(1280, 800);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(11, 31, 22);
            Controls.Add(web);

            tray.Icon = Icon; tray.Text = "Twinly"; tray.Visible = true;
            var menu = new ContextMenuStrip();
            miOpen.Font = new Font(menu.Font, FontStyle.Bold);
            menu.Items.AddRange(new ToolStripItem[] { miOpen, miToggle, new ToolStripSeparator(), miQuit });
            tray.ContextMenuStrip = menu;
            miOpen.Click += (s, e) => ShowApp();
            miToggle.Click += (s, e) => { if (rx.Power == "off") { var err = rx.Start(settings); if (err != null) Balloon(Strings.T(err), ToolTipIcon.Warning); } else rx.Stop(); };
            miQuit.Click += (s, e) => Quit();
            tray.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowApp(); };
            rx.PowerChanged += (o, n) => UpdateTray();
            UpdateTray();

            timer.Tick += (s, e) => rx.Tick(() => { if (settings.Notify) Balloon(Strings.T("live"), ToolTipIcon.Info); });
            timer.Start();
            overlay = new Overlay(rx, () => settings.Overlay, () => ShowApp(), () => recorder.Recording, () => recOverride = !recorder.Recording);
            var recTimer = new Timer { Interval = 1000 };
            recTimer.Tick += (s, e) =>
            {
                bool live = rx.Power == "live";
                if (!live) recOverride = null;
                recorder.Sync(live && (recOverride ?? settings.RecAuto), rx.Window, rx.Pid);
            };
            recTimer.Start();
            Recorder.Warm();

            Api.DetectGpu();
            _ = Api.CheckForUpdate();
            var upd = new Timer { Interval = 30 * 60 * 1000 };
            upd.Tick += async (s, e) =>
            {
                var before = Api.UpdateVersion;
                await Api.CheckForUpdate();
                if (Api.UpdateVersion.Length > 0 && Api.UpdateVersion != before) Balloon(Strings.T("update") + " " + Api.UpdateVersion, ToolTipIcon.Info);
            };
            upd.Start();
            if (autostart) { var err = rx.Start(settings); if (err != null) Balloon(Strings.T(err), ToolTipIcon.Warning); }
        }

        static Icon LoadIcon()
        {
            try { using (var s = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico")) return new Icon(s); }
            catch { return SystemIcons.Application; }
        }

        protected override void SetVisibleCore(bool value)
        {
            // Started with Windows: stay in the tray without showing the window.
            if (autostart && !shownOnce) { value = false; if (!IsHandleCreated) CreateHandle(); }
            base.SetVisibleCore(value);
        }

        protected override async void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            StyleTitle();
            await InitWeb();
        }

        void StyleTitle()
        {
            int bgr = settings.Dark ? (settings.Xmas ? 0x161F0B : 0x101214) : (settings.Xmas ? 0xECF2EA : 0xE7EDF2); // COLORREF is 0x00BBGGRR
            Native.StyleTitleBar(Handle, settings.Dark, bgr);
        }

        async Task InitWeb()
        {
            try
            {
                var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Twinly", "WebView2");
                var opts = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                var env = await CoreWebView2Environment.CreateAsync(null, dataDir, opts);
                await web.EnsureCoreWebView2Async(env);
            }
            catch (Exception)
            {
                MessageBox.Show(Strings.T("webview"), "Twinly", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Quit(); return;
            }
            var core = web.CoreWebView2;
            // Everything on https://twinly.app is answered here: the UI files from the ui folder and /api/* by HandleApi.
            // (A virtual-host folder mapping would swallow /api/* requests before this event sees them.)
            core.AddWebResourceRequestedFilter("https://" + Host + "/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnApi;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.NewWindowRequested += (s, e) => { e.Handled = true; };
            core.Navigate("https://" + Host + "/index.html");
        }

        static readonly string UiDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui");
        static readonly Dictionary<string, string> Mime = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".html"] = "text/html; charset=utf-8", [".js"] = "text/javascript; charset=utf-8", [".css"] = "text/css; charset=utf-8",
            [".json"] = "application/json", [".svg"] = "image/svg+xml", [".png"] = "image/png", [".jpg"] = "image/jpeg",
            [".woff2"] = "font/woff2", [".woff"] = "font/woff", [".mp3"] = "audio/mpeg", [".ico"] = "image/x-icon",
        };

        async void OnApi(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            var deferral = e.GetDeferral();
            var envw = web.CoreWebView2.Environment;
            try
            {
                var uri = new Uri(e.Request.Uri);
                var path = Uri.UnescapeDataString(uri.AbsolutePath);
                if (path.StartsWith("/api/"))
                {
                    var name = path.Substring("/api/".Length);
                    string body = null;
                    if (e.Request.Method == "POST" && e.Request.Content != null)
                        using (var r = new StreamReader(e.Request.Content, Encoding.UTF8)) body = r.ReadToEnd();
                    object result;
                    try { result = await HandleApi(name, e.Request.Method, body); }
                    catch (Exception ex) { Log.Write("api " + name, ex); result = Api.Fail("Errore interno"); }
                    var bytes = Encoding.UTF8.GetBytes(json.Serialize(result));
                    e.Response = envw.CreateWebResourceResponse(new MemoryStream(bytes), 200, "OK", "Content-Type: application/json; charset=utf-8\r\nCache-Control: no-store");
                    return;
                }
                // static UI file, never outside the ui folder
                if (path == "/") path = "/index.html";
                var file = Path.GetFullPath(Path.Combine(UiDir, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
                if (!file.StartsWith(UiDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
                {
                    e.Response = envw.CreateWebResourceResponse(null, 404, "Not Found", "");
                    return;
                }
                string type;
                if (!Mime.TryGetValue(Path.GetExtension(file), out type)) type = "application/octet-stream";
                var data = File.ReadAllBytes(file);
                e.Response = envw.CreateWebResourceResponse(new MemoryStream(data), 200, "OK", "Content-Type: " + type + "\r\nCache-Control: no-cache");
            }
            catch (Exception ex)
            {
                Log.Write("request " + e.Request.Uri, ex);
                e.Response = envw.CreateWebResourceResponse(null, 500, "Error", "");
            }
            finally { deferral.Complete(); }
        }

        async Task<object> HandleApi(string name, string method, string body)
        {
            Dictionary<string, object> obj = null;
            if (!string.IsNullOrEmpty(body)) { try { obj = json.DeserializeObject(body) as Dictionary<string, object>; } catch { } }
            switch (name)
            {
                case "state":
                    return Api.Ok("power", rx.Power, "error", rx.Error, "files", Api.Files(), "srv", new Dictionary<string, object>
                    {
                        ["found"] = rx.Exe != null,
                        ["supports"] = new Dictionary<string, object> { ["pin"] = rx.SupportsPin, ["mp4"] = Recorder.Ffmpeg != null },
                        ["gpu"] = Api.Gpu, ["version"] = rx.Version, ["app"] = typeof(Api).Assembly.GetName().Version.ToString(3), ["update"] = Api.UpdateVersion, ["remote"] = rx.Remote,
                        ["recording"] = recorder.Recording, ["saving"] = recorder.Saving, ["recError"] = recorder.Error,
                        ["updating"] = Api.UpdateProgress, ["updateError"] = Api.UpdateError
                    });
                case "config":
                    if (method == "POST")
                    {
                        if (body == null || !settings.Set(body)) return Api.Fail("bad json");
                        Strings.Lang = settings.Lang; UpdateTray(); StyleTitle();
                        SetAutostart(settings.Boot);
                        rx.Apply(settings);
                        return Api.Ok();
                    }
                    return Api.Ok("config", settings.Raw == null ? null : json.DeserializeObject(settings.Raw));
                case "start":
                    { var err = rx.Start(settings); return err == null ? Api.Ok() : Api.Fail(err); }
                case "stop":
                    rx.Stop(); return Api.Ok();
                case "diag":
                    return await Task.Run(() => Api.Diag(rx));
                case "screenshot":
                    {
                        var h = rx.Window;
                        var res = await Task.Run(() => Api.Screenshot(h));
                        Activate();
                        return res;
                    }
                case "focus":
                    return Api.Ok("ok", Native.Focus(rx.Window));
                case "open":
                    Api.Open(obj); return Api.Ok();
                case "update":
                    if (Api.UpdateProgress < 0) _ = InstallUpdate();
                    return Api.Ok();
                case "checkupdate":
                    Task.Run(() => Api.CheckForUpdate()).Wait(20000);   // off the UI thread: no deadlock
                    if (Api.UpdateCheckError.Length > 0 && Api.UpdateVersion.Length == 0) return Api.Fail("Impossibile controllare gli aggiornamenti");
                    return Api.Ok("update", Api.UpdateVersion);
                default:
                    return Api.Fail("unknown");
            }
        }

        static void SetAutostart(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    var want = "\"" + Application.ExecutablePath + "\" --autostart";
                    if (on) { if ((k.GetValue("Twinly") as string) != want) k.SetValue("Twinly", want); }
                    else if (k.GetValue("Twinly") != null) k.DeleteValue("Twinly");
                }
            }
            catch { }
        }

        void UpdateTray()
        {
            if (InvokeRequired) { BeginInvoke((Action)UpdateTray); return; }
            miOpen.Text = Strings.T("open");
            miToggle.Text = Strings.T(rx.Power == "off" ? "start" : "stop");
            miQuit.Text = Strings.T("quit");
            var st = rx.Power == "live" ? "live" : rx.Power;
            var t = "Twinly · " + Strings.T(st);
            tray.Text = t.Length > 63 ? t.Substring(0, 63) : t;
        }

        void Balloon(string text, ToolTipIcon icon) => tray.ShowBalloonTip(3000, "Twinly", text, icon);

        public void ShowApp()
        {
            if (InvokeRequired) { BeginInvoke((Action)ShowApp); return; }
            shownOnce = true;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); shownOnce = true; }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && e.CloseReason == CloseReason.UserClosing && settings.Tray)
            {
                e.Cancel = true; Hide();
                if (!trayHintShown) { trayHintShown = true; Balloon(Strings.T("tray"), ToolTipIcon.Info); }
                return;
            }
            rx.Stop();
            tray.Visible = false;
            base.OnFormClosing(e);
        }

        /// <summary>Download the new installer, run it silently (Windows asks for permission once), close Twinly; the installer reopens it.</summary>
        async Task InstallUpdate()
        {
            var file = await Api.DownloadUpdate();
            if (file == null) return;
            Api.UpdateProgress = 101;
            try
            {
                Process.Start(new ProcessStartInfo(file, "/SILENT /SUPPRESSMSGBOXES /NORESTART /UPDATE=1") { UseShellExecute = true, Verb = "runas" });
                Quit();
            }
            catch (Exception ex)
            {
                // most often: the Windows permission prompt was declined
                Log.Write("update start", ex);
                Api.UpdateError = "Aggiornamento annullato"; Api.UpdateProgress = -1;
            }
        }

        public void Quit()
        {
            quitting = true;
            try { overlay?.Close(); } catch { }
            try { recorder.Shutdown(); } catch { }
            rx.Stop();
            tray.Visible = false;
            Application.Exit();
        }
    }
}
