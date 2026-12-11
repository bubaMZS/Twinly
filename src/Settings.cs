using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace Twinly
{
    /// <summary>The settings the web UI saves (settings.json in %APPDATA%\Twinly), plus typed accessors.</summary>
    class Settings
    {
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Twinly");
        static readonly string FilePath = Path.Combine(Dir, "settings.json");
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public string Raw { get; private set; }
        Dictionary<string, object> d = new Dictionary<string, object>();

        public static Settings Load()
        {
            var s = new Settings();
            try { if (File.Exists(FilePath)) s.Set(File.ReadAllText(FilePath, Encoding.UTF8), false); } catch { }
            return s;
        }

        /// <summary>Replace with a JSON object from the UI. Returns false if it isn't valid JSON.</summary>
        public bool Set(string json, bool save = true)
        {
            Dictionary<string, object> parsed;
            try { parsed = Json.DeserializeObject(json) as Dictionary<string, object>; } catch { return false; }
            if (parsed == null) return false;
            d = parsed; Raw = json;
            if (save)
            {
                try { Directory.CreateDirectory(Dir); File.WriteAllText(FilePath, json, new UTF8Encoding(false)); } catch { }
            }
            return true;
        }

        object Get(string a, string b = null)
        {
            if (!d.TryGetValue(a, out var v)) return null;
            if (b == null) return v;
            return v is Dictionary<string, object> m && m.TryGetValue(b, out var w) ? w : null;
        }
        bool B(object o, bool def) => o is bool x ? x : def;

        public string Lang { get { var l = Get("lang") as string; return string.IsNullOrEmpty(l) ? "en" : l; } }
        public string Name
        {
            get
            {
                var n = (Get("name") as string ?? "").Replace("\"", "").Replace("\\", "").Trim();
                return n.Length == 0 ? "Twinly-PC" : (n.Length > 40 ? n.Substring(0, 40) : n);
            }
        }
        public string Res => Get("res") as string ?? "1080p";
        public int Fps { get { var f = Get("fps"); return f is int i && (i == 30 || i == 60) ? i : 60; } }
        public bool Full => B(Get("rx", "full"), true);
        public bool Audio => B(Get("rx", "audio"), true);
        public bool LowLatency => B(Get("rx", "lowlat"), true);
        public bool Overlay => B(Get("rx", "overlay"), true);
        public bool Pin => B(Get("dev", "pin"), false);
        public string PinCode { get { var p = Get("pinCode") as string ?? ""; var o = new StringBuilder(); foreach (var c in p) if (char.IsDigit(c)) o.Append(c); return o.ToString(); } }
        public bool Notify => B(Get("dev", "notify"), true);
        public bool RecAuto => B(Get("recAuto"), false);
        public bool Boot => B(Get("sys", "boot"), false);
        public bool Tray => B(Get("sys", "tray"), true);
        public bool Dark { get { var t = Get("theme") as string; return t != "light"; } }
        public bool Xmas => B(Get("xmas"), true);

        /// <summary>Settings that require restarting UxPlay when they change.</summary>
        public string ReceiverKey => string.Join("|", Name, Res, Fps, Full, Audio, LowLatency, Pin, PinCode, RecAuto);
    }
}
