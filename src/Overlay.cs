using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Twinly
{
    /// <summary>
    /// Floating control bar drawn over the right side of the iPhone window (the black bars in full screen).
    /// It appears when the mouse moves over the iPhone window and fades away after a few seconds.
    /// A layered, non-activating window: it never takes the focus away from the iPhone window.
    /// </summary>
    class Overlay : Form
    {
        readonly Receiver rx;
        readonly Func<bool> enabled;
        readonly Action openApp, toggleRec;
        readonly Func<bool> recording;
        readonly Timer tick = new Timer { Interval = 40 };

        class Item { public string Key; public Rectangle R; }
        readonly List<Item> items = new List<Item>();

        IntPtr target;
        float scale = 1f;
        int alpha, panelW, panelH, tipW;
        Point lastCursor;
        DateTime lastMove = DateTime.MinValue, lastVolPoll = DateTime.MinValue, savedAt = DateTime.MinValue;
        string hover, pressed;
        bool dragging, busy;
        float volume = 1f; bool muted, hasAudio;
        Rectangle sliderR;
        string lastFrameKey = "";

        // saved window placement of the iPhone window while Twinly keeps it in full screen
        int savedStyle; Rectangle savedRect; bool weMadeFull;

        static readonly Color Accent = Color.FromArgb(255, 122, 47);

        public Overlay(Receiver rx, Func<bool> enabled, Action openApp, Func<bool> recording, Action toggleRec)
        {
            this.rx = rx; this.enabled = enabled; this.openApp = openApp; this.recording = recording; this.toggleRec = toggleRec;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            tick.Tick += (s, e) => { try { Step(); } catch (Exception ex) { Log.Write("overlay", ex); } };
            tick.Start();
        }

        protected override bool ShowWithoutActivation => true;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { W.SetWindowDisplayAffinity(Handle, 0x11); } catch { }   // WDA_EXCLUDEFROMCAPTURE: never in recordings
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Style = unchecked((int)0x80000000);                      // WS_POPUP
                cp.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8;           // LAYERED | TOOLWINDOW | NOACTIVATE | TOPMOST
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }          // WM_MOUSEACTIVATE -> MA_NOACTIVATE
            base.WndProc(ref m);
        }

        // ---------- state ----------

        void Step()
        {
            var h = rx.Power == "live" && enabled() ? rx.Window : IntPtr.Zero;
            if (h == IntPtr.Zero || W.IsIconic(h) || !W.IsWindowVisible(h))
            {
                target = IntPtr.Zero;
                FadeTo(0, Rectangle.Empty);
                return;
            }
            target = h;
            W.GetWindowRect(h, out var wr);
            var rect = Rectangle.FromLTRB(wr.Left, wr.Top, wr.Right, wr.Bottom);
            W.GetCursorPos(out var cp);
            var cur = new Point(cp.X, cp.Y);
            var fg = W.GetForegroundWindow();
            bool ours = fg == h || fg == Handle;

            try { scale = Math.Max(1f, W.GetDpiForWindow(h) / 96f); } catch { scale = 1f; }
            Layout();

            var panel = new Rectangle(rect.Right - (int)(20 * scale) - panelW, rect.Top + (rect.Height - panelH) / 2, panelW, panelH);
            if (cur != lastCursor) { if (rect.Contains(cur)) lastMove = DateTime.Now; lastCursor = cur; }
            bool overPanel = panel.Contains(cur);
            bool show = ours && rect.Width > panelW * 2 && rect.Height > panelH + 40 &&
                        (dragging || overPanel || (rect.Contains(cur) && (DateTime.Now - lastMove).TotalSeconds < 2.5));
            if (busy) show = false;

            if (show && (DateTime.Now - lastVolPoll).TotalSeconds > 1 && !dragging)
            {
                lastVolPoll = DateTime.Now;
                hasAudio = AppVolume.TryGet(rx.Pid, out volume, out muted);
            }
            FadeTo(show ? 255 : 0, panel);
        }

        void FadeTo(int to, Rectangle panel)
        {
            int next = to > alpha ? Math.Min(to, alpha + 60) : Math.Max(to, alpha - 30);
            if (next == 0 && alpha == 0) { if (Visible) Hide(); return; }
            alpha = next;
            if (panel.IsEmpty) { if (alpha == 0 && Visible) Hide(); return; }
            Render(new Point(panel.Left - tipW, panel.Top));
            if (!Visible) Show();
        }

        void Layout()
        {
            int u(int v) => (int)Math.Round(v * scale);
            panelW = u(60); tipW = u(220);
            items.Clear();
            int y = u(12), x = (panelW - u(40)) / 2, b = u(40), gap = u(6);
            y += u(20) + gap;                                           // session timer
            Add("open", x, y, b); y += b + gap * 2;
            sliderR = new Rectangle(x, y, b, u(110)); items.Add(new Item { Key = "vol", R = sliderR }); y += sliderR.Height + gap;
            Add("mute", x, y, b); y += b + gap * 2;
            Add("shot", x, y, b); y += b + gap;
            Add("rec", x, y, b); y += b + gap;
            Add("pin", x, y, b); y += b + gap;
            Add("full", x, y, b); y += b + gap * 2;
            Add("disc", x, y, b); y += b + u(12);
            panelH = y;
        }
        void Add(string key, int x, int y, int s) => items.Add(new Item { Key = key, R = new Rectangle(x, y, s, s) });

        // ---------- drawing ----------

        void Render(Point at)
        {
            int w = tipW + panelW, h = panelH;
            var key = string.Join("|", at, alpha, hover, pressed, volume.ToString("0.00"), muted, hasAudio, Pinned(), Full(), recording(), Elapsed(), savedAt > DateTime.Now.AddSeconds(-2), scale);
            if (key == lastFrameKey) return;
            lastFrameKey = key;
            using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.TranslateTransform(tipW, 0);
                    DrawPanel(g);
                    g.ResetTransform();
                    DrawTip(g);
                }
                W.SetBitmap(Handle, bmp, at, (byte)alpha);
            }
        }

        void DrawPanel(Graphics g)
        {
            float r = 18 * scale;
            using (var path = Round(new RectangleF(0.5f, 0.5f, panelW - 1, panelH - 1), r))
            using (var bg = new SolidBrush(Color.FromArgb(215, 16, 18, 22)))
            using (var border = new Pen(Color.FromArgb(55, 255, 255, 255), Math.Max(1f, scale)))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
            }
            using (var f = new Font("Segoe UI Semibold", 12f * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var dot = new SolidBrush(Color.FromArgb(255, 59, 48)))
            using (var tb = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
            {
                var t = Elapsed();
                var sz = g.MeasureString(t, f);
                float tx = (panelW - sz.Width - 8 * scale) / 2, ty = 12 * scale + (20 * scale - sz.Height) / 2;
                g.FillEllipse(dot, tx, ty + sz.Height / 2 - 3 * scale, 6 * scale, 6 * scale);
                g.DrawString(t, f, tb, tx + 8 * scale, ty);
            }
            foreach (var it in items)
            {
                if (it.Key == "vol") { DrawSlider(g, it.R); continue; }
                bool hot = hover == it.Key, down = pressed == it.Key;
                bool on = (it.Key == "pin" && Pinned()) || (it.Key == "full" && Full()) || (it.Key == "mute" && muted);
                bool recOn = it.Key == "rec" && recording();
                Color fill = it.Key == "disc" || recOn ? Color.FromArgb(hot ? 255 : 220, 229, 57, 53)
                           : on ? Color.FromArgb(hot ? 255 : 225, Accent)
                           : Color.FromArgb(hot ? 46 : 18, 255, 255, 255);
                var rc = it.R; if (down) rc.Inflate(-(int)scale, -(int)scale);
                using (var b = new SolidBrush(fill)) g.FillEllipse(b, rc);
                var ink = on && it.Key != "disc" ? Color.FromArgb(26, 20, 17) : Color.White;
                using (var p = new Pen(ink, 1.8f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                using (var fb = new SolidBrush(ink))
                    Icon(g, it.Key, RectangleF.Inflate(rc, -11 * scale, -11 * scale), p, fb);
            }
        }

        void DrawSlider(Graphics g, Rectangle r)
        {
            float tw = 6 * scale, x = r.Left + (r.Width - tw) / 2;
            var track = new RectangleF(x, r.Top + 6 * scale, tw, r.Height - 12 * scale);
            float v = muted ? 0 : volume;
            var fill = new RectangleF(track.X, track.Bottom - track.Height * v, tw, track.Height * v);
            using (var tp = Round(track, tw / 2)) using (var b = new SolidBrush(Color.FromArgb(hasAudio ? 50 : 25, 255, 255, 255))) g.FillPath(b, tp);
            if (v > 0.001f) using (var fp = Round(fill, tw / 2)) using (var b = new SolidBrush(Color.FromArgb(hasAudio ? 255 : 110, Accent))) g.FillPath(b, fp);
            float ky = track.Bottom - track.Height * v, kr = (hover == "vol" || dragging ? 8 : 6.5f) * scale;
            using (var k = new SolidBrush(Color.FromArgb(hasAudio ? 255 : 140, 255, 255, 255))) g.FillEllipse(k, track.X + tw / 2 - kr, ky - kr, kr * 2, kr * 2);
        }

        void DrawTip(Graphics g)
        {
            if (hover == null || dragging && hover != "vol") return;
            var it = items.Find(i => i.Key == hover);
            if (it == null) return;
            var text = Tip(hover);
            using (var f = new Font("Segoe UI", 12.5f * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                var sz = g.MeasureString(text, f);
                float pw = sz.Width + 22 * scale, ph = sz.Height + 12 * scale;
                float x = tipW - 10 * scale - pw, y = it.R.Top + it.R.Height / 2f - ph / 2;
                if (hover == "vol") y = Math.Max(0, sliderR.Top + sliderR.Height / 2f - ph / 2);
                using (var path = Round(new RectangleF(x, y, pw, ph), ph / 2))
                using (var bg = new SolidBrush(Color.FromArgb(230, 16, 18, 22)))
                using (var tb = new SolidBrush(Color.White))
                {
                    g.FillPath(bg, path);
                    g.DrawString(text, f, tb, x + 11 * scale, y + 6 * scale);
                }
            }
        }

        string Tip(string key)
        {
            switch (key)
            {
                case "open": return Strings.T("open");
                case "vol": return Strings.T("ov_volume") + "  " + (int)Math.Round((muted ? 0 : volume) * 100) + "%" + (hasAudio ? "" : " · " + Strings.T("ov_noaudio"));
                case "mute": return Strings.T(muted ? "ov_unmute" : "ov_mute");
                case "shot": return savedAt > DateTime.Now.AddSeconds(-2) ? Strings.T("ov_saved") : Strings.T("ov_shot");
                case "pin": return Strings.T(Pinned() ? "ov_unpin" : "ov_pin");
                case "full": return Strings.T(Full() ? "ov_exitfull" : "ov_full");
                case "disc": return Strings.T("ov_disc");
                case "rec": return Strings.T(recording() ? "ov_recstop" : "ov_rec");
            }
            return "";
        }

        void Icon(Graphics g, string key, RectangleF r, Pen p, Brush fill)
        {
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, s = r.Width;
            switch (key)
            {
                case "open":   // phone
                    using (var ph = Round(new RectangleF(cx - s * 0.3f, r.Y, s * 0.6f, s), s * 0.14f)) g.DrawPath(p, ph);
                    g.DrawLine(p, cx - s * 0.08f, r.Bottom - s * 0.16f, cx + s * 0.08f, r.Bottom - s * 0.16f);
                    break;
                case "mute":   // speaker (+ waves or cross)
                    var sp = new[] { new PointF(r.X, cy - s * 0.17f), new PointF(r.X + s * 0.22f, cy - s * 0.17f), new PointF(r.X + s * 0.5f, r.Y + s * 0.08f),
                                     new PointF(r.X + s * 0.5f, r.Bottom - s * 0.08f), new PointF(r.X + s * 0.22f, cy + s * 0.17f), new PointF(r.X, cy + s * 0.17f) };
                    g.DrawPolygon(p, sp);
                    if (muted) { g.DrawLine(p, r.X + s * 0.68f, cy - s * 0.17f, r.Right, cy + s * 0.17f); g.DrawLine(p, r.X + s * 0.68f, cy + s * 0.17f, r.Right, cy - s * 0.17f); }
                    else { g.DrawArc(p, r.X + s * 0.38f, cy - s * 0.22f, s * 0.36f, s * 0.44f, -50, 100); g.DrawArc(p, r.X + s * 0.4f, cy - s * 0.42f, s * 0.6f, s * 0.84f, -50, 100); }
                    break;
                case "shot":   // camera
                    using (var body = Round(new RectangleF(r.X, r.Y + s * 0.22f, s, s * 0.66f), s * 0.12f)) g.DrawPath(p, body);
                    g.DrawLine(p, cx - s * 0.16f, r.Y + s * 0.22f, cx - s * 0.08f, r.Y + s * 0.08f);
                    g.DrawLine(p, cx - s * 0.08f, r.Y + s * 0.08f, cx + s * 0.08f, r.Y + s * 0.08f);
                    g.DrawLine(p, cx + s * 0.08f, r.Y + s * 0.08f, cx + s * 0.16f, r.Y + s * 0.22f);
                    g.DrawEllipse(p, cx - s * 0.17f, r.Y + s * 0.38f, s * 0.34f, s * 0.34f);
                    break;
                case "pin":    // push pin
                    g.DrawEllipse(p, cx - s * 0.22f, r.Y, s * 0.44f, s * 0.44f);
                    g.DrawLine(p, cx, r.Y + s * 0.44f, cx, r.Bottom);
                    g.DrawLine(p, cx - s * 0.3f, r.Y + s * 0.52f, cx + s * 0.3f, r.Y + s * 0.52f);
                    break;
                case "full":   // corners out / in
                    float a = s * 0.3f;
                    bool inward = Full();
                    foreach (var (px, py, dx, dy) in new[] { (r.X, r.Y, 1, 1), (r.Right, r.Y, -1, 1), (r.X, r.Bottom, 1, -1), (r.Right, r.Bottom, -1, -1) })
                    {
                        if (!inward) { g.DrawLine(p, px, py, px + dx * a, py); g.DrawLine(p, px, py, px, py + dy * a); }
                        else { float qx = px + dx * a, qy = py + dy * a; g.DrawLine(p, qx, qy, qx - dx * a, qy); g.DrawLine(p, qx, qy, qx, qy - dy * a); }
                    }
                    break;
                case "rec":    // record dot / stop square
                    if (recording()) g.FillRectangle(fill, cx - s * 0.26f, cy - s * 0.26f, s * 0.52f, s * 0.52f);
                    else using (var red = new SolidBrush(Color.FromArgb(255, 80, 80))) g.FillEllipse(red, cx - s * 0.32f, cy - s * 0.32f, s * 0.64f, s * 0.64f);
                    break;
                case "disc":   // power
                    g.DrawArc(p, r.X + s * 0.08f, r.Y + s * 0.12f, s * 0.84f, s * 0.84f, -55, 290);
                    g.DrawLine(p, cx, r.Y, cx, cy);
                    break;
            }
        }

        static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        string Elapsed()
        {
            if (rx.Power != "live" || rx.LiveSince == default(DateTime)) return "0:00";
            var t = DateTime.Now - rx.LiveSince;
            return t.TotalHours >= 1 ? ((int)t.TotalHours) + ":" + t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00") : ((int)t.TotalMinutes) + ":" + t.Seconds.ToString("00");
        }

        // ---------- the iPhone window ----------

        bool Pinned() => target != IntPtr.Zero && (W.GetWindowLong(target, -20) & 0x8) != 0;

        bool Full()
        {
            if (target == IntPtr.Zero) return false;
            W.GetWindowRect(target, out var wr);
            var mon = Screen.FromHandle(target).Bounds;
            return wr.Left <= mon.Left && wr.Top <= mon.Top && wr.Right >= mon.Right && wr.Bottom >= mon.Bottom;
        }

        void TogglePin()
        {
            W.SetWindowPos(target, Pinned() ? (IntPtr)(-2) : (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // NOSIZE|NOMOVE|NOACTIVATE
        }

        void ToggleFull()
        {
            const int WS_CAPTION = 0x00C00000, WS_THICKFRAME = 0x00040000, WS_OVERLAPPEDWINDOW = 0x00CF0000;
            var mon = Screen.FromHandle(target).Bounds;
            int style = W.GetWindowLong(target, -16);
            if (!Full())
            {
                W.GetWindowRect(target, out var wr);
                savedStyle = style; savedRect = Rectangle.FromLTRB(wr.Left, wr.Top, wr.Right, wr.Bottom); weMadeFull = true;
                W.SetWindowLong(target, -16, style & ~(WS_CAPTION | WS_THICKFRAME));
                W.SetWindowPos(target, IntPtr.Zero, mon.X, mon.Y, mon.Width, mon.Height, 0x0004 | 0x0020 | 0x0040); // NOZORDER|FRAMECHANGED|SHOWWINDOW
            }
            else
            {
                Rectangle to;
                if (weMadeFull) { W.SetWindowLong(target, -16, savedStyle); to = savedRect; }
                else
                {
                    // started full screen by UxPlay: give it a normal window, 3/4 of the screen height, phone shaped
                    W.SetWindowLong(target, -16, style | WS_OVERLAPPEDWINDOW);
                    int hh = mon.Height * 3 / 4, ww = Math.Min(mon.Width * 3 / 4, hh * 9 / 16 + 200);
                    to = new Rectangle(mon.X + (mon.Width - ww) / 2, mon.Y + (mon.Height - hh) / 2, ww, hh);
                }
                weMadeFull = false;
                W.SetWindowPos(target, IntPtr.Zero, to.X, to.Y, to.Width, to.Height, 0x0004 | 0x0020 | 0x0040);
            }
        }

        async void Screenshot()
        {
            var h = target;
            busy = true; alpha = 0; Hide();
            try
            {
                var res = await Task.Run(() => Api.Screenshot(h));
                if (res.TryGetValue("ok", out var ok) && ok is bool b && b) savedAt = DateTime.Now;
            }
            catch (Exception ex) { Log.Write("overlay screenshot", ex); }
            finally { busy = false; lastMove = DateTime.Now; hover = "shot"; }
        }

        void SetVolumeAt(int y)
        {
            float top = sliderR.Top + 6 * scale, h = sliderR.Height - 12 * scale;
            volume = Math.Max(0f, Math.Min(1f, (top + h - y) / h));
            AppVolume.Set(rx.Pid, volume, volume > 0.001f ? false : (bool?)null);
            if (volume > 0.001f) muted = false;
            lastVolPoll = DateTime.Now;
        }

        // ---------- mouse ----------

        string HitTest(Point p)
        {
            var local = new Point(p.X - tipW, p.Y);
            foreach (var it in items) if (it.R.Contains(local)) return it.Key;
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            lastMove = DateTime.Now;
            if (dragging) { SetVolumeAt(e.Y); return; }
            hover = HitTest(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e) { if (!dragging) hover = null; }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var k = HitTest(e.Location);
            if (k == "vol") { dragging = true; Capture = true; SetVolumeAt(e.Y); return; }
            pressed = k;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging) { dragging = false; Capture = false; return; }
            var k = HitTest(e.Location);
            var was = pressed; pressed = null;
            if (k == null || k != was || target == IntPtr.Zero) return;
            try
            {
                switch (k)
                {
                    case "open": openApp(); break;
                    case "mute": muted = !muted; AppVolume.Set(rx.Pid, null, muted); lastVolPoll = DateTime.Now; break;
                    case "shot": Screenshot(); break;
                    case "pin": TogglePin(); break;
                    case "full": ToggleFull(); break;
                    case "disc": rx.Restart(); break;
                    case "rec": toggleRec(); break;
                }
            }
            catch (Exception ex) { Log.Write("overlay " + k, ex); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            volume = Math.Max(0f, Math.Min(1f, volume + (e.Delta > 0 ? 0.05f : -0.05f)));
            AppVolume.Set(rx.Pid, volume, false); muted = false; lastVolPoll = DateTime.Now;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tick.Dispose();
            base.Dispose(disposing);
        }

        static class W
        {
            [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
            [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
            [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
            [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }

            [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
            [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
            [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
            [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
            [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
            [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
            [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint affinity);
            [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
            [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
            [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
            [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
            [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
            [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
            [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
            [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
            [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pos, ref SIZE size, IntPtr src, ref POINT srcPos, int key, ref BLEND blend, int flags);

            public static void SetBitmap(IntPtr h, Bitmap bmp, Point at, byte alpha)
            {
                IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = IntPtr.Zero, old = IntPtr.Zero;
                try
                {
                    hb = bmp.GetHbitmap(Color.FromArgb(0));
                    old = SelectObject(mem, hb);
                    var size = new SIZE { cx = bmp.Width, cy = bmp.Height };
                    var src = new POINT(); var dst = new POINT { X = at.X, Y = at.Y };
                    var blend = new BLEND { Op = 0, Flags = 0, Alpha = alpha, Format = 1 };
                    UpdateLayeredWindow(h, screen, ref dst, ref size, mem, ref src, 0, ref blend, 2);
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, screen);
                    if (hb != IntPtr.Zero) { SelectObject(mem, old); DeleteObject(hb); }
                    DeleteDC(mem);
                }
            }
        }
    }
}
