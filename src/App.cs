// Ventanas transparentes, menú, avisos y ajustes
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Dragoncito")]
[assembly: System.Reflection.AssemblyProduct("Dragoncito")]
[assembly: System.Reflection.AssemblyVersion("2.8.1.0")]

namespace Dragoncito
{
    static class Win
    {
        [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct RC { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BF { public byte Op, Flags, Alpha, Fmt; }
        [StructLayout(LayoutKind.Sequential)] public struct BI { public int Size, W, H; public short Planes, Bits; public int Comp, Img, XP, YP, Used, Imp; }
        [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref PT size, IntPtr src, ref PT sp, int key, ref BF bf, int flags);
        [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BI bi, int use, out IntPtr bits, IntPtr sec, int off);
        [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int f);
        [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RC r);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32")] public static extern bool SetProcessDPIAware();
        [DllImport("user32")] public static extern bool DestroyIcon(IntPtr h);
    }

    // Ventana con transparencia por píxel
    class Layer : Form
    {
        IntPtr dc, bmp, old, bits; int bw, bh; readonly bool through;
        public Layer(bool clickThrough) { through = clickThrough; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Text = "Dragoncito"; }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x8000000 | 8 | (through ? 0x20 : 0); return c; } }
        void Free() { if (dc != IntPtr.Zero) { Win.SelectObject(dc, old); Win.DeleteObject(bmp); Win.DeleteDC(dc); dc = IntPtr.Zero; } }
        protected override void Dispose(bool d) { Free(); base.Dispose(d); }
        public void Present(int[] px, int w, int h, int x, int y)
        {
            if (!IsHandleCreated) return;
            if (dc == IntPtr.Zero || bw != w || bh != h)
            {
                Free(); dc = Win.CreateCompatibleDC(IntPtr.Zero); Win.BI bi = new Win.BI(); bi.Size = 40; bi.W = w; bi.H = -h; bi.Planes = 1; bi.Bits = 32;
                bmp = Win.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0); old = Win.SelectObject(dc, bmp); bw = w; bh = h;
            }
            Marshal.Copy(px, 0, bits, w * h);
            Win.PT p = new Win.PT(x, y), s = new Win.PT(w, h), z = new Win.PT(0, 0); Win.BF bf = new Win.BF(); bf.Alpha = 255; bf.Fmt = 1;
            Win.UpdateLayeredWindow(Handle, IntPtr.Zero, ref p, ref s, dc, ref z, 0, ref bf, 2);
        }
    }

    // Cartel pixelado estilo juego de bloques
    static class Sign
    {
        public static int[] Make(string title, string body, bool danger, int px, out int w, out int h)
        {
            using (Font fb = new Font("Verdana", 11, FontStyle.Bold, GraphicsUnit.Pixel)) using (Font f = new Font("Verdana", 11, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                SizeF a, b; using (Bitmap t = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(t)) { g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; a = g.MeasureString(title, fb); b = g.MeasureString(body, f); }
                int sw = (int)Math.Max(a.Width, b.Width) + 16, sh = (int)(a.Height + b.Height) + 13;
                using (Bitmap s = new Bitmap(sw, sh, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(s))
                    {
                        g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                        Color edge = Color.Black, back = danger ? Color.FromArgb(176, 34, 34) : Color.FromArgb(58, 54, 64), hi = danger ? Color.FromArgb(232, 88, 76) : Color.FromArgb(120, 114, 130), lo = danger ? Color.FromArgb(110, 16, 20) : Color.FromArgb(34, 31, 39);
                        int B = sh - 5;     // 5 px finales para el pico
                        Fill(g, edge, 1, 0, sw - 2, B); Fill(g, edge, 0, 1, sw, B - 2); Fill(g, hi, 1, 1, sw - 2, B - 2); Fill(g, lo, 2, 2, sw - 3, B - 3); Fill(g, back, 2, 2, sw - 4, B - 4);
                        int c = sw / 2; for (int i = 0; i < 4; i++) { Fill(g, edge, c - 5 + i, B - 1 + i, 10 - 2 * i, 2); Fill(g, back, c - 4 + i, B - 2 + i, 8 - 2 * i, 2); }
                        Shadowed(g, title, fb, danger ? Color.FromArgb(255, 236, 120) : Color.FromArgb(140, 240, 130), 6, 4); Shadowed(g, body, f, Color.White, 6, 4 + a.Height);
                    }
                    w = sw * px; h = sh * px; int[] o = new int[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Color q = s.GetPixel(x / px, y / px); o[y * w + x] = q.A == 0 ? 0 : (-16777216 | q.R << 16 | q.G << 8 | q.B); }
                    return o;
                }
            }
        }
        static void Fill(Graphics g, Color c, int x, int y, int w, int h) { using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        static void Shadowed(Graphics g, string s, Font f, Color c, float x, float y) { using (SolidBrush d = new SolidBrush(Color.FromArgb(c.R / 4, c.G / 4, c.B / 4))) g.DrawString(s, f, d, x + 1, y + 1); using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, x, y); }
    }

    class Config
    {
        public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DragoncitoBloques");
        public Dictionary<string, string> D = new Dictionary<string, string>();
        static string F { get { return Path.Combine(Dir, "ajustes.ini"); } }
        public Config() { try { foreach (string l in File.ReadAllLines(F)) { int i = l.IndexOf('='); if (i > 0) D[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); } } catch { } }
        public int Get(string k, int d) { string s; int v; return D.TryGetValue(k, out s) && int.TryParse(s, out v) ? v : d; }
        public void Set(string k, int v) { D[k] = v.ToString(CultureInfo.InvariantCulture); try { Directory.CreateDirectory(Dir); List<string> l = new List<string>(); foreach (KeyValuePair<string, string> p in D) l.Add(p.Key + "=" + p.Value); File.WriteAllLines(F, l.ToArray()); } catch { } }
    }

    // Los audios van dentro del .exe. Si hay una carpeta "sonidos" al lado, sus WAV los sustituyen
    class Sounds
    {
        readonly Dictionary<string, System.Media.SoundPlayer> all = new Dictionary<string, System.Media.SoundPlayer>(); System.Media.SoundPlayer cur;
        public Sounds()
        {
            System.Reflection.Assembly me = typeof(Sounds).Assembly;
            foreach (string f in me.GetManifestResourceNames()) if (f.EndsWith(".wav")) try { System.Media.SoundPlayer p = new System.Media.SoundPlayer(me.GetManifestResourceStream(f)); p.Load(); all[Path.GetFileNameWithoutExtension(f)] = p; } catch { }
            try { foreach (string f in Directory.GetFiles(Path.Combine(Application.StartupPath, "sonidos"), "*.wav")) try { System.Media.SoundPlayer p = new System.Media.SoundPlayer(f); p.Load(); all[Path.GetFileNameWithoutExtension(f)] = p; } catch { } } catch { }
        }
        public void Play(string n) { System.Media.SoundPlayer p; if (all.TryGetValue(n, out p)) try { cur = p; p.Play(); } catch { } }
        public void Stop() { if (cur != null) try { cur.Stop(); } catch { } cur = null; }
    }

    class Pet : Layer
    {
        readonly Config cfg = new Config(); readonly Sampler sam = new Sampler(); readonly Games games = new Games(); readonly Sounds snd = new Sounds(); readonly List<Rule> rules = Rule.Defaults();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer(); readonly Stopwatch clock = Stopwatch.StartNew(); readonly NotifyIcon tray = new NotifyIcon(); readonly Layer sign = new Layer(true), bait = new Layer(true);
        Dragon d; Renderer r; double last, lastDraw, lastSec, muteUntil = -1, signUntil = -1; int[] signPx; int signW, signH; string signKey = "";
        bool down, dragging; Point downAt, off; bool hidden; ContextMenuStrip menu; IntPtr iconH; readonly double quitAt; Question asked, lastAsked; double nextAsk = 120; int greeted = -1; readonly Random rnd = new Random(); ContextMenuStrip replies;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "DragoncitoBloques";

        public Pet(double quit)
            : base(false)
        {
            quitAt = quit; sam.Port = cfg.Get("puerto", 8085); foreach (Rule q in rules) q.Limit = cfg.Get(q.Key, (int)q.Limit);
            BuildDragon(); menu = new ContextMenuStrip(); menu.Opening += delegate { BuildMenu(); }; BuildMenu();
            tray.ContextMenuStrip = menu; tray.Text = "Dragoncito"; MakeIcon(); tray.Visible = true; tray.DoubleClick += delegate { ShowStatus(); };
            SystemEvents.DisplaySettingsChanged += Displays;
            timer.Interval = 15; timer.Tick += delegate { Tick(); };
        }
        protected override void OnShown(EventArgs e) { base.OnShown(e); sam.Start(); timer.Start(); Greet(); }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); sam.Stop(); snd.Stop(); SystemEvents.DisplaySettingsChanged -= Displays; tray.Visible = false; tray.Dispose(); base.OnFormClosed(e); }

        float DpiScale() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f; }
        void BuildDragon()
        {
            int size = Math.Max(0, Math.Min(3, cfg.Get("tam", 1))); float sc = (float)Math.Round(new[] { 2f, 3f, 4f, 6f }[size] * DpiScale()); r = new Renderer(Math.Max(2, sc));
            Dragon o = d; d = new Dragon(r, Environment.TickCount); d.Theme = Theme.All[Math.Max(0, Math.Min(Theme.All.Length - 1, cfg.Get("color", 0)))]; d.Quiet = cfg.Get("quieto", 0) == 1; d.Sound = delegate(string n) { if (!hidden && cfg.Get("sonido", 1) == 1) snd.Play(n); };
            Rectangle a = Screen.PrimaryScreen.WorkingArea; if (o != null) { d.X = o.X; d.Y = o.Y; d.WantSleep = o.WantSleep; } else { d.X = a.Left + a.Width * .7f; d.Y = a.Bottom; }
            Displays(null, null); if (!d.OnGround || d.Height > 1) d.Drop(); if (d.WantSleep) d.Sleep(true);
        }
        void Displays(object s, EventArgs e)
        {
            if (InvokeRequired) { BeginInvoke(new EventHandler(Displays), s, e); return; }
            List<Area> l = new List<Area>(); foreach (Screen c in Screen.AllScreens) { Rectangle w = c.WorkingArea; l.Add(new Area(w.Left, w.Top, w.Right, w.Bottom)); } d.ResetAreas(l);
        }
        void MakeIcon()
        {
            Renderer q = new Renderer(2); Dragon g = new Dragon(q, 1); g.Theme = d.Theme; g.Areas.Add(new Area(0, 0, 999, 500)); g.X = 500; g.Y = 500; for (int i = 0; i < 12; i++) g.Update(.05f); g.Render();
            using (Bitmap b = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                int ox = (int)q.HeadX - 14, oy = (int)q.HeadY - 5; for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { int sx = ox + x, sy = oy + y; if (sx >= 0 && sy >= 0 && sx < q.W && sy < q.H) b.SetPixel(x, y, Color.FromArgb(q.Out[sy * q.W + sx])); }
                IntPtr h = b.GetHicon(); tray.Icon = Icon.FromHandle(h); if (iconH != IntPtr.Zero) Win.DestroyIcon(iconH); iconH = h;
            }
        }

        // ---- Menú ----
        ToolStripMenuItem Item(string t, Action a) { ToolStripMenuItem m = new ToolStripMenuItem(t); if (a != null) m.Click += delegate { a(); }; return m; }
        ToolStripMenuItem Check(string t, bool on, Action a) { ToolStripMenuItem m = Item(t, a); m.Checked = on; return m; }
        void BuildMenu()
        {
            menu.Items.Clear(); double now = clock.Elapsed.TotalSeconds; ToolStripItemCollection I = menu.Items;
            ToolStripMenuItem fd = Item("Dar de comer", null); fd.DropDownItems.Add(Item("Sorpresa", delegate { d.Feed(); }));
            // El cubo rúnico sólo se ve abriendo el menú con Mayús pulsada
            for (int i = 0; i < Food.All.Length; i++) { int k = i; if (k < Food.Normal || (ModifierKeys & Keys.Shift) != 0) fd.DropDownItems.Add(Item(Food.All[i].Name, delegate { d.Feed(k); })); } fd.Enabled = !d.Reborn; I.Add(fd); I.Add(Item("Acariciar", delegate { d.Pet(); })); I.Add(Item("Escupir fuego", delegate { d.Breathe(); }));
            ToolStripMenuItem tk = Item("Truco en el aire", null); tk.DropDownItems.Add(Item("Sorpresa", delegate { d.DoTrick(-1); })); for (int i = 0; i < Dragon.Tricks; i++) { int k = i; tk.DropDownItems.Add(Item(Dragon.TrickName[i], delegate { d.DoTrick(k); })); } tk.Enabled = !d.Reborn; I.Add(tk);
            I.Add(Check("Dormir", d.WantSleep, delegate { d.Sleep(!d.WantSleep); }));
            if (d.Areas.Count > 1) I.Add(Item("Volar a la otra pantalla", delegate { int f = d.Free(true); if (f < 0) { Say("Modo juego", "La otra pantalla está ocupada", false, 4); return; } d.WantSleep = false; d.FlyTo(f); }));
            I.Add(Check("Quedarse quieto", d.Quiet, delegate { d.Quiet = !d.Quiet; cfg.Set("quieto", d.Quiet ? 1 : 0); }));
            if (d.Areas.Count > 1) I.Add(Check("Dejar libre la pantalla principal", cfg.Get("libre", 0) == 1, delegate { cfg.Set("libre", 1 - cfg.Get("libre", 0)); }));
            I.Add(Item("Charlar un rato", Ask)); I.Add(new ToolStripSeparator()); I.Add(Item("Ver estado del PC", ShowStatus));
            ToolStripMenuItem u = Item("Avisarme cuando...", null);
            string[] names = { "Procesador", "Memoria", "Disco", "Temperatura del procesador", "Temperatura de la gráfica", "Memoria gráfica (VRAM)" };
            for (int i = 0; i < rules.Count; i++) { Rule q = rules[i]; ToolStripMenuItem s = Item(names[i] + ": " + q.Limit + " " + q.Unit, null); foreach (int o in q.Options) { int v = o; s.DropDownItems.Add(Check(v + " " + q.Unit, (int)q.Limit == v, delegate { q.Limit = v; cfg.Set(q.Key, v); })); } u.DropDownItems.Add(s); }
            I.Add(u); bool muted = now < muteUntil; I.Add(Check("Silenciar avisos una hora", muted, delegate { muteUntil = muted ? -1 : clock.Elapsed.TotalSeconds + 3600; if (!muted) d.Calm(); }));
            I.Add(Item("Probar un aviso", delegate { Alert(rules[0], 97, true); }));
            I.Add(new ToolStripSeparator());
            ToolStripMenuItem c = Item("Color", null); for (int i = 0; i < Theme.All.Length; i++) { int k = i; c.DropDownItems.Add(Check(Theme.All[i].Name, d.Theme == Theme.All[i], delegate { d.Theme = Theme.All[k]; cfg.Set("color", k); MakeIcon(); })); } I.Add(c);
            ToolStripMenuItem z = Item("Tamaño", null); string[] zs = { "Pequeño", "Mediano", "Grande", "Gigante" }; for (int i = 0; i < 4; i++) { int k = i; z.DropDownItems.Add(Check(zs[i], cfg.Get("tam", 1) == i, delegate { cfg.Set("tam", k); BuildDragon(); })); } I.Add(z);
            I.Add(Check("Saludar y preguntar", cfg.Get("charla", 1) == 1, delegate { cfg.Set("charla", 1 - cfg.Get("charla", 1)); })); I.Add(Check("Sonidos", cfg.Get("sonido", 1) == 1, delegate { int v = 1 - cfg.Get("sonido", 1); cfg.Set("sonido", v); if (v == 0) snd.Stop(); }));
            I.Add(Check("Abrir al iniciar Windows", AutoStart(), delegate { SetAuto(!AutoStart()); }));
            I.Add(new ToolStripSeparator()); I.Add(Item("Salir", delegate { Close(); }));
        }
        static bool AutoStart() { try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null; } catch { return false; } }
        static void SetAuto(bool on) { try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (on) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\""); else k.DeleteValue(RunName, false); } } catch { } }

        // ---- Carteles y avisos ----
        void Say(string t, string b, bool danger, double secs)
        {
            asked = null;    // un cartel nuevo sustituye a la pregunta
            string key = t + "|" + b + danger; if (key != signKey) { signPx = Sign.Make(t, b, danger, Math.Max(1, (int)Math.Round(DpiScale() * 1.5f)), out signW, out signH); signKey = key; }
            signUntil = clock.Elapsed.TotalSeconds + secs; if (!hidden && !sign.Visible) sign.Show(); PlaceSign();
        }
        void PlaceSign()
        {
            if (signPx == null || !sign.Visible) return; Rectangle a = Screen.FromPoint(new Point((int)d.X, (int)d.Y - 20)).WorkingArea;
            int x = (int)(d.X - r.W / 2f + r.HeadX - signW / 2f), y = (int)(d.Y - (r.H - Renderer.Foot * r.Scale) + r.HeadY - signH - (d.Anger ? 13 : 4) * r.Scale);
            sign.Present(signPx, signW, signH, Math.Max(a.Left, Math.Min(a.Right - signW, x)), Math.Max(a.Top, Math.Min(a.Bottom - signH, y)));
        }
        static string V(float v, string u) { return v < 0 ? "sin dato" : Math.Round(v) + " " + u; }
        void ShowStatus()
        {
            Readings q = sam.Now; Say("Estado del PC", "Procesador: " + V(q.Cpu, "%") + "  ·  " + V(q.CpuTemp, "°C") + "\nMemoria: " + V(q.Mem, "%") + "\nDisco: " + V(q.Disk, "%") + "\nGráfica: " + V(q.GpuTemp, "°C") + "\nVRAM: " + V(q.Vram, "%") + (q.VramTotal > 0 ? "  ·  " + (q.VramUsed / 1024).ToString("0.0") + " de " + (q.VramTotal / 1024).ToString("0.#") + " GB" : "") + (sam.LhmOk ? "" : "\nAbre LibreHardwareMonitor para\nver la temperatura del procesador"), false, 9);
        }
        void Alert(Rule q, float v, bool test)
        {
            string b = q.Msg + ": " + V(v, q.Unit); if (test) b += " (prueba)"; d.Alarm(7); Say(q.Title, b, true, 9);
            try { tray.ShowBalloonTip(8000, q.Title, b, ToolTipIcon.Warning); } catch { }
        }

        // ---- Charla ----
        void Greet() { int h = DateTime.Now.Hour; greeted = Chat.Period(h); if (cfg.Get("charla", 1) == 1) Say(Chat.Greeting(h), "Soy Dragoncito. Haz clic para acariciarme", false, 6); else Say("¡Hola! Soy Dragoncito", "Haz clic para acariciarme", false, 5); }
        void Ask()
        {
            Question q = Chat.Pick(DateTime.Now.Hour, lastAsked, rnd); Say(q.Text, "Haz clic en mí para responder", false, 20); asked = lastAsked = q; nextAsk = clock.Elapsed.TotalSeconds + 2700 + rnd.Next(1800);    // la próxima, en 45-75 min
        }
        void Answer()
        {
            Question q = asked; signUntil = clock.Elapsed.TotalSeconds + 20; if (replies != null) replies.Dispose(); replies = new ContextMenuStrip();
            for (int i = 0; i < q.Answers.Length; i++) { string r = q.Replies[i]; replies.Items.Add(Item(q.Answers[i], delegate { d.Pet(); Say("Dragoncito", r, false, 7); })); }
            replies.Show(Cursor.Position);
        }
        // Saluda al cambiar de mañana a tarde o noche y pregunta de vez en cuando, sin molestar
        void Talk(double now, bool gaming)
        {
            if (gaming || cfg.Get("charla", 1) != 1 || hidden || now < muteUntil || sign.Visible || dragging || menu.Visible || d.Reborn || d.WantSleep) return;
            int h = DateTime.Now.Hour; if (Chat.Period(h) != greeted) { Greet(); return; }
            if (now > nextAsk) Ask();
        }

        // ---- Bucle ----
        void Tick()
        {
            double now = clock.Elapsed.TotalSeconds; if (quitAt > 0 && now > quitAt) { Close(); return; }
            bool fast = dragging || !d.OnGround || d.State == St.Land || d.State == St.Walk || d.State == St.Fire || d.State == St.Happy || d.State == St.Shake || d.State == St.Alert || d.State == St.Eat || d.Reborn || d.FoodOut || d.Sick;
            if (now - lastDraw < (fast ? .012 : d.State == St.Sleep && d.T > 2 ? .06 : .028)) return;
            float dt = (float)(now - last); last = now; lastDraw = now;
            Point m = Cursor.Position; d.LookX = m.X; d.LookY = m.Y; float mx = m.X - d.X, my = m.Y - d.Y; d.HasLook = mx * mx + my * my < 150f * 150f * r.Scale * r.Scale / 9;
            if (dragging) d.DragTo(m.X - off.X, m.Y - off.Y, dt);
            d.Update(dt);
            if (now - lastSec >= 1) { float el = (float)Math.Min(3, now - lastSec); lastSec = now; EachSecond(now, el); }
            if (hidden) return; DrawBait();
            d.Render(); Present(r.Out, r.W, r.H, (int)Math.Round(d.X - r.W / 2f), (int)Math.Round(d.Y - (r.H - Renderer.Foot * r.Scale)));
            if (sign.Visible) { if (now > signUntil) { sign.Hide(); asked = null; } else PlaceSign(); }
        }
        // Comida que cae: va en su propia ventana, que deja pasar los clics
        void DrawBait()
        {
            if (!d.FoodOut) { if (bait.Visible) bait.Hide(); return; }
            if (!bait.Visible) bait.Show(); int n; int[] px = Food.All[d.FoodKind].Sprite(d.FoodPx, d.FoodRot, out n); bait.Present(px, n, n, (int)Math.Round(d.FoodX - n / 2f), (int)Math.Round(d.FoodY - n / 2f));
        }
        void EachSecond(double now, float dt)
        {
            Readings q = sam.Now; Rule hit = null; foreach (Rule u in rules) if (u.Step(q, dt) && hit == null) hit = u;
            if (hit != null && now > muteUntil) Alert(hit, hit.Get(q), false);
            string t = "Dragoncito · CPU " + V(q.Cpu, "%") + (q.CpuTemp > 0 ? " " + V(q.CpuTemp, "°C") : ""); if (t.Length < 64) tray.Text = t;
            // Con un juego se queda en otra pantalla, o se esconde si no hay ninguna libre
            HashSet<int> busy = games.Scan(); Talk(now, busy.Count > 0); if (d.Areas.Count > 1 && cfg.Get("libre", 0) == 1) busy.Add(Array.FindIndex(Screen.AllScreens, c => c.Primary));
            d.Busy = busy; if (!dragging) d.Avoid(); bool want = !dragging && d.Free(false) < 0;
            if (want != hidden) { hidden = want; Visible = !want; if (want) { sign.Hide(); bait.Hide(); snd.Stop(); } }
            if (!hidden) { Win.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); if (sign.Visible) Win.SetWindowPos(sign.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
        }
        // ---- Ratón ----
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; downAt = Cursor.Position; off = new Point(downAt.X - (int)d.X, downAt.Y - (int)d.Y); Capture = true; } }
        protected override void OnMouseMove(MouseEventArgs e) { if (down && !dragging && !d.Reborn) { Point p = Cursor.Position; if (Math.Abs(p.X - downAt.X) + Math.Abs(p.Y - downAt.Y) > 7) { dragging = true; d.Grab(); } } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { menu.Show(Cursor.Position); return; }
            if (!down) return; down = false; Capture = false; if (dragging) { dragging = false; d.Drop(); } else if (asked != null) Answer(); else d.Pet();
        }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (dragging && MouseButtons == MouseButtons.None) { down = dragging = false; d.Drop(); } }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] a)
        {
            bool first; using (Mutex m = new Mutex(true, "DragoncitoBloques.Unico", out first))
            {
                if (!first) return; try { Win.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                double q = 0; if (a.Length == 2 && a[0] == "--salir-tras") double.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out q);
                Application.Run(new Pet(q)); GC.KeepAlive(m);
            }
        }
    }
}
