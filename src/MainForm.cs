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

namespace Riflesso
{
    class MainForm : Form
    {
        const string Host = "riflesso.app";
        readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(11, 31, 22) };
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ToolStripMenuItem miOpen = new ToolStripMenuItem(), miToggle = new ToolStripMenuItem(), miQuit = new ToolStripMenuItem();
        readonly Timer timer = new Timer { Interval = 500 };
        readonly Receiver rx = new Receiver();
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        Settings settings = Settings.Load();
        readonly bool autostart;
        bool quitting, trayHintShown, shownOnce;

        public MainForm(bool autostart)
        {
            this.autostart = autostart;
            Strings.Lang = settings.Lang;
            Text = "Riflesso";
            Icon = LoadIcon();
            ClientSize = new Size(1280, 800);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(11, 31, 22);
            Controls.Add(web);

            tray.Icon = Icon; tray.Text = "Riflesso"; tray.Visible = true;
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

            Api.DetectGpu();
            _ = Api.CheckForUpdate();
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
                var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Riflesso", "WebView2");
                var opts = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                var env = await CoreWebView2Environment.CreateAsync(null, dataDir, opts);
                await web.EnsureCoreWebView2Async(env);
            }
            catch (Exception)
            {
                MessageBox.Show(Strings.T("webview"), "Riflesso", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Quit(); return;
            }
            var core = web.CoreWebView2;
            var ui = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui");
            core.SetVirtualHostNameToFolderMapping(Host, ui, CoreWebView2HostResourceAccessKind.DenyCors);
            core.AddWebResourceRequestedFilter("https://" + Host + "/api/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnApi;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.NewWindowRequested += (s, e) => { e.Handled = true; };
            core.Navigate("https://" + Host + "/index.html");
        }

        async void OnApi(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            var deferral = e.GetDeferral();
            try
            {
                var uri = new Uri(e.Request.Uri);
                var name = uri.AbsolutePath.Substring("/api/".Length);
                string body = null;
                if (e.Request.Method == "POST" && e.Request.Content != null)
                    using (var r = new StreamReader(e.Request.Content, Encoding.UTF8)) body = r.ReadToEnd();
                object result = await HandleApi(name, e.Request.Method, body);
                var bytes = Encoding.UTF8.GetBytes(json.Serialize(result));
                e.Response = web.CoreWebView2.Environment.CreateWebResourceResponse(new MemoryStream(bytes), 200, "OK", "Content-Type: application/json; charset=utf-8\r\nCache-Control: no-store");
            }
            catch
            {
                e.Response = web.CoreWebView2.Environment.CreateWebResourceResponse(null, 500, "Error", "");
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
                        ["supports"] = new Dictionary<string, object> { ["pin"] = rx.SupportsPin, ["mp4"] = rx.SupportsMp4 },
                        ["gpu"] = Api.Gpu, ["version"] = rx.Version, ["update"] = Api.UpdateVersion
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
                    if (Api.UpdateUrl.Length > 0) Process.Start(new ProcessStartInfo(Api.UpdateUrl) { UseShellExecute = true });
                    return Api.Ok();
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
                    if (on) { if ((k.GetValue("Riflesso") as string) != want) k.SetValue("Riflesso", want); }
                    else if (k.GetValue("Riflesso") != null) k.DeleteValue("Riflesso");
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
            var t = "Riflesso · " + Strings.T(st);
            tray.Text = t.Length > 63 ? t.Substring(0, 63) : t;
        }

        void Balloon(string text, ToolTipIcon icon) => tray.ShowBalloonTip(3000, "Riflesso", text, icon);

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

        public void Quit()
        {
            quitting = true;
            rx.Stop();
            tray.Visible = false;
            Application.Exit();
        }
    }
}
