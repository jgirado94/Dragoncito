// Lectura de CPU, memoria, disco y temperaturas, y reglas de aviso
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace Dragoncito
{
    public class Readings { public float Cpu = -1, Mem = -1, Disk = -1, CpuTemp = -1, GpuTemp = -1, Vram = -1, VramUsed = -1, VramTotal = -1; }   // -1 = sin dato

    public class Rule
    {
        public string Key, Title, Msg, Unit; public float Limit, Secs, Clear; public Func<Readings, float> Get; public int[] Options;
        float over, quiet; public bool Active;
        public const float Repeat = 300;
        public Rule(string k, string title, string msg, string unit, float limit, float secs, int[] opts, Func<Readings, float> get) { Key = k; Title = title; Msg = msg; Unit = unit; Limit = limit; Secs = secs; Options = opts; Get = get; Clear = unit == "%" ? 5 : 3; }
        // Devuelve true en el momento en que toca avisar
        public bool Step(Readings r, float dt)
        {
            float v = Get(r); if (quiet > 0) quiet -= dt;
            // Una bajada breve resta tiempo en vez de poner la cuenta a cero; sin dato (-1) sí la borra
            if (v >= Limit) over = Math.Min(over + dt, Secs); else { over = v < 0 ? 0 : Math.Max(over - dt * 2, 0); if (v < Limit - Clear) Active = false; }
            if (over >= Secs && quiet <= 0) { Active = true; quiet = Repeat; return true; }
            return false;
        }
        public static List<Rule> Defaults()
        {
            List<Rule> l = new List<Rule>();
            l.Add(new Rule("cpu", "¡Procesador al límite!", "Uso del procesador", "%", 90, 20, new[] { 70, 80, 90, 95 }, r => r.Cpu));
            l.Add(new Rule("mem", "¡Memoria casi llena!", "Memoria en uso", "%", 90, 10, new[] { 75, 80, 90, 95 }, r => r.Mem));
            l.Add(new Rule("disk", "¡Disco saturado!", "Actividad del disco", "%", 95, 40, new[] { 80, 90, 95, 99 }, r => r.Disk));
            l.Add(new Rule("cput", "¡El procesador quema!", "Temperatura del procesador", "°C", 88, 15, new[] { 75, 80, 85, 88, 92 }, r => r.CpuTemp));
            l.Add(new Rule("gput", "¡La gráfica quema!", "Temperatura de la gráfica", "°C", 85, 6, new[] { 75, 80, 85, 90 }, r => r.GpuTemp));
            l.Add(new Rule("vram", "¡Memoria gráfica casi llena!", "VRAM en uso", "%", 95, 20, new[] { 80, 85, 90, 95, 98 }, r => r.Vram));
            return l;
        }
    }

    class Gpu { public float Used = -1, Total = -1, Load = -1; }

    public static class Lhm
    {
        static float Num(object o)
        {
            string s = o as string; if (s == null) return -1; StringBuilder b = new StringBuilder();
            foreach (char c in s) { if (char.IsDigit(c)) b.Append(c); else if (c == ',' || c == '.') b.Append('.'); else if (b.Length > 0) break; }
            float v; return float.TryParse(b.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : -1;
        }
        public static void Parse(string json, Readings r)
        {
            JavaScriptSerializer js = new JavaScriptSerializer(); js.MaxJsonLength = 20000000; js.RecursionLimit = 200;
            float[] best = { -1, -1, -1, -1 };  // cpu preferida, cpu máx, gpu preferida, gpu máx
            Dictionary<string, Gpu> gpus = new Dictionary<string, Gpu>();
            Walk(js.DeserializeObject(json) as Dictionary<string, object>, "", "", best, gpus);
            r.CpuTemp = best[0] > 0 ? best[0] : best[1]; r.GpuTemp = best[2] > 0 ? best[2] : best[3];
            // Con varias gráficas (p. ej. la integrada del Ryzen) cuenta la que más VRAM tiene
            foreach (Gpu g in gpus.Values) if (g.Used >= 0 && g.Total > 0 && g.Total > r.VramTotal) { r.VramUsed = g.Used; r.VramTotal = g.Total; r.Vram = 100 * g.Used / g.Total; }
            if (r.Vram < 0) foreach (Gpu g in gpus.Values) r.Vram = Math.Max(r.Vram, g.Load);
        }
        static string Str(Dictionary<string, object> n, string k) { object o; return n.TryGetValue(k, out o) && o is string ? (string)o : ""; }
        static void Walk(Dictionary<string, object> n, string hw, string dev, float[] best, Dictionary<string, Gpu> gpus)
        {
            if (n == null) return;
            string img = Str(n, "ImageURL").ToLowerInvariant(), id = Str(n, "SensorId").ToLowerInvariant(), text = Str(n, "Text"), val = Str(n, "Value");
            if (img.EndsWith("/cpu.png")) hw = "cpu"; else if (img.EndsWith("/nvidia.png") || img.EndsWith("/ati.png") || img.EndsWith("/amd.png") || img.EndsWith("/intel.png")) { hw = "gpu"; dev = text; }
            else if (img.EndsWith("/mainboard.png") || img.EndsWith("/hdd.png") || img.EndsWith("/ram.png") || img.EndsWith("/chip.png")) hw = "";
            string kind = id.Contains("gpu") ? "gpu" : id.Contains("cpu/") ? "cpu" : id != "" ? "" : hw;
            bool temp = Str(n, "Type") == "Temperature" || id.Contains("/temperature/") || val.Contains("°C");
            if (temp && kind != "")
            {
                float v = Num(val);
                if (v > 0 && v < 150 && text.IndexOf("Distance", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    if (kind == "cpu") { if (text.Contains("Tctl") || text.Contains("Package")) best[0] = Math.Max(best[0], v); best[1] = Math.Max(best[1], v); }
                    else { if (text == "GPU Core") best[2] = Math.Max(best[2], v); best[3] = Math.Max(best[3], v); }
                }
            }
            if (kind == "gpu" && text.StartsWith("GPU Memory"))
            {
                string[] q = id.Split('/'); string key = q.Length > 2 ? q[1] + "/" + q[2] : dev; Gpu g; if (!gpus.TryGetValue(key, out g)) gpus[key] = g = new Gpu();
                float v = Num(val) * (val.EndsWith("GB") ? 1024 : 1);
                if (text == "GPU Memory Used") g.Used = v; else if (text == "GPU Memory Total") g.Total = v; else if (text == "GPU Memory" && val.EndsWith("%")) g.Load = v;
            }
            object c; if (n.TryGetValue("Children", out c) && c is IEnumerable) foreach (object k in (IEnumerable)c) Walk(k as Dictionary<string, object>, hw, dev, best, gpus);
        }
    }

    public class Sampler
    {
        [StructLayout(LayoutKind.Sequential)] class MEM { public uint len = 64, load; public ulong a, b, c, d, e, f, g; }
        [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx([In, Out] MEM m);
        [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        public volatile Readings Now = new Readings();
        public volatile bool LhmOk; public int Port = 8085;
        long i0, k0, u0; List<PerformanceCounter> disks; int n; float[] nv = { -1, -1, -1 }; volatile bool stop; bool noNv;

        public void Start() { Thread t = new Thread(Loop); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start(); }
        public void Stop() { stop = true; }
        void Loop()
        {
            GetSystemTimes(out i0, out k0, out u0);
            while (!stop) { Thread.Sleep(1000); try { Now = Sample(); } catch { } n++; }
        }
        Readings Sample()
        {
            Readings r = new Readings(); long i, k, u;
            if (GetSystemTimes(out i, out k, out u)) { long tot = k - k0 + u - u0; if (tot > 0) r.Cpu = 100f * (tot - (i - i0)) / tot; i0 = i; k0 = k; u0 = u; }
            MEM m = new MEM(); if (GlobalMemoryStatusEx(m)) r.Mem = m.load;
            r.Disk = Disk();
            string json = Http();
            if (json != null) { try { Lhm.Parse(json, r); LhmOk = r.CpuTemp > 0; } catch { LhmOk = false; } } else LhmOk = false;
            if (r.GpuTemp < 0 || r.Vram < 0)
            {
                if (n % 5 == 0) nv = Nvidia(); if (r.GpuTemp < 0) r.GpuTemp = nv[0];
                if (r.Vram < 0 && nv[2] > 0) { r.VramUsed = nv[1]; r.VramTotal = nv[2]; r.Vram = 100 * nv[1] / nv[2]; }
            }
            return r;
        }
        float Disk()
        {
            try
            {
                if (disks == null || n % 300 == 299)
                {
                    List<PerformanceCounter> l = new List<PerformanceCounter>();
                    foreach (string s in new PerformanceCounterCategory("PhysicalDisk").GetInstanceNames()) if (s != "_Total") { PerformanceCounter c = new PerformanceCounter("PhysicalDisk", "% Idle Time", s, true); c.NextValue(); l.Add(c); }
                    if (disks != null) foreach (PerformanceCounter c in disks) c.Dispose();
                    disks = l; return -1;
                }
                float b = -1; foreach (PerformanceCounter c in disks) b = Math.Max(b, Math.Max(0, Math.Min(100, 100 - c.NextValue()))); return b;
            }
            catch { disks = new List<PerformanceCounter>(); return -1; }
        }
        string Http()
        {
            try
            {
                HttpWebRequest q = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + Port + "/data.json"); q.Proxy = null; q.Timeout = 900; q.ReadWriteTimeout = 900; q.KeepAlive = false;
                using (WebResponse a = q.GetResponse()) using (StreamReader s = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
            }
            catch { return null; }
        }
        static float[] None { get { return new float[] { -1, -1, -1 }; } }
        // "45, 5432, 12282" -> temperatura, MB usados, MB totales
        public static float[] ParseNvidia(string line)
        {
            float[] r = None; if (line == null) return r; string[] p = line.Split(',');
            for (int i = 0; i < 3 && i < p.Length; i++) { float v; if (float.TryParse(p[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) r[i] = v; }
            return r[1] < 0 ? new[] { r[0], -1, -1 } : r;
        }
        float[] Nvidia()
        {
            if (noNv) return None;
            string exe = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"); if (!File.Exists(exe)) { noNv = true; return None; }
            try
            {
                ProcessStartInfo i = new ProcessStartInfo(exe, "--query-gpu=temperature.gpu,memory.used,memory.total --format=csv,noheader,nounits"); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true;
                using (Process p = Process.Start(i)) { if (!p.WaitForExit(2500)) { p.Kill(); return None; } return ParseNvidia(p.StandardOutput.ReadLine()); }
            }
            catch { return None; }
        }
    }
}
