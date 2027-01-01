// Panel de casillas con iconos: el menú del dragón. Todo se dibuja por código
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Dragoncito
{
    // Una casilla. Icon: dibujo por letras; Px: dibujo de 16x16 ya en colores
    public class Slot
    {
        public Func<string> Label; public Action Click; public Action<int> Wheel; public Func<bool> On; public Func<bool> Enabled; public string Icon; public int[] Px; public int Swatch = -1;
        public Slot(string icon, string label, Action click) { Icon = icon; Label = delegate { return label; }; Click = click; }
        public Slot(string icon, Func<string> label, Action click) { Icon = icon; Label = label; Click = click; }
        public bool Usable { get { return Enabled == null || Enabled(); } }
    }

    class Panel : Layer
    {
        [DllImport("user32")] static extern short GetAsyncKeyState(int k);
        [DllImport("user32")] static extern IntPtr WindowFromPoint(Point p);
        public const int Cols = 5, Rows = 2, Cell = 18, Edge = 3, Head = 10;    // en "píxeles"
        public const int W = Cols * Cell + 2 * Edge, H = Rows * Cell + Head + 2 * Edge; readonly int p;
        readonly Font font = new Font("Verdana", 11, FontStyle.Regular, GraphicsUnit.Pixel); readonly Stopwatch clock = Stopwatch.StartNew();
        public List<Slot> Slots = new List<Slot>(); public string[] Lines; public Action<int> Pick;    // Lines: respuestas en texto, en vez de casillas
        public Func<string> Idle = delegate { return ""; }; public Func<IntPtr> Friend;    // Friend: la ventana del dragón; pulsarla no cierra el panel
        int hover = -1, pressed = -1, turn; double seen, drawn; public bool Open { get; private set; }
        public Panel(float dpi) : base(false) { p = Math.Max(1, (int)Math.Round(dpi * 2)); Cursor = Cursors.Hand; }
        public Size Area { get { return new Size(W * p, H * p); } }

        public void OpenAt(int x, int y)
        {
            Rectangle a = Screen.FromPoint(new Point(x, y)).WorkingArea; Location = new Point(Math.Max(a.Left, Math.Min(a.Right - W * p, x)), Math.Max(a.Top, Math.Min(a.Bottom - H * p, y)));
            Open = true; hover = pressed = -1; seen = clock.Elapsed.TotalSeconds; at = Location; if (!Visible) Show(); Draw();
        }
        Point at;
        public void CloseIt() { if (!Open) return; Open = false; Lines = null; Hide(); }
        public void Turn(List<Slot> s) { Slots = s; Lines = null; hover = pressed = -1; turn++; seen = clock.Elapsed.TotalSeconds; if (Open) { hover = Hit(PointToClient(Cursor.Position)); Draw(); } }
        public void Ask(string[] answers, Action<int> pick) { Turn(new List<Slot>()); Lines = answers; Pick = pick; }

        // Se llama en cada paso del dragón: anima y se cierra si se pulsa fuera o nadie lo usa
        public void Poll()
        {
            if (!Open) return; double now = clock.Elapsed.TotalSeconds; Point m = Cursor.Position; bool inside = new Rectangle(at, Area).Contains(m); if (inside) seen = now;
            if (!inside && ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8000) != 0 && (Friend == null || WindowFromPoint(m) != Friend())) { CloseIt(); return; }
            if (now - seen > 10) { CloseIt(); return; } if (!inside && hover >= 0) { hover = pressed = -1; Draw(); }
            if (now - drawn > (hover >= 0 ? .05 : .5)) Draw();
        }
        int Hit(Point q)
        {
            int x = q.X / p - Edge, y = q.Y / p - Edge - Head; if (q.X < 0 || q.Y < 0 || x < 0 || y < 0 || x >= Cols * Cell || y >= Rows * Cell) return -1;
            if (Lines != null) { int r = y / 12; return r < Lines.Length ? r : -1; } int i = y / Cell * Cols + x / Cell; return i < Slots.Count && Slots[i].Usable ? i : -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); if (h != hover) { hover = h; Draw(); } }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = hover = Hit(e.Location); Draw(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { CloseIt(); return; } int h = Hit(e.Location), q = pressed; pressed = -1; if (h < 0 || h != q) { if (Open) Draw(); return; } Press(h);
        }
        protected override void OnMouseWheel(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0 && Lines == null && Slots[h].Wheel != null) { Slots[h].Wheel(e.Delta > 0 ? 1 : -1); Draw(); } }
        public void Press(int i) { if (Lines != null) { Action<int> a = Pick; a(i); return; } Slots[i].Click(); if (Open) Draw(); }

        // ---- Dibujo ----
        static int Shade(int c, float k) { return Math.Min(255, (int)((c >> 16 & 255) * k)) << 16 | Math.Min(255, (int)((c >> 8 & 255) * k)) << 8 | Math.Min(255, (int)((c & 255) * k)); }
        static uint Hash(int x, int y) { uint n = (uint)(x * 73856093) ^ (uint)(y * 19349663); n ^= n >> 13; n *= 1274126177; return n ^ n >> 16; }
        static readonly float[] Grain = { 1f, .93f, 1.06f, .97f };
        readonly int[] lo = new int[W * H];
        void Fill(int c, int x, int y, int w, int h) { for (int j = Math.Max(0, y); j < Math.Min(H, y + h); j++) for (int i = Math.Max(0, x); i < Math.Min(W, x + w); i++) lo[j * W + i] = c; }
        void Stone(int c, int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) lo[j * W + i] = Shade(c, Grain[Hash(i / 2, j) & 3]); }
        void Bevel(int a, int b, int x, int y, int w, int h) { Fill(a, x, y, w, 1); Fill(a, x, y, 1, h); Fill(b, x, y + h - 1, w, 1); Fill(b, x + w - 1, y, 1, h); }
        const string Ink = "kwgdroybcvpn"; static readonly int[] Inks = { 0x14141c, 0xffffff, 0xb4b1b8, 0x6a666e, 0xf02c3a, 0xff9a1f, 0xffd23a, 0x4f8fe8, 0x4fcfd0, 0x5fd04a, 0xb05cf0, 0x8a5a34 };
        void Art(string[] r, int x, int y, bool dim)
        {
            x += (16 - r[0].Length) / 2; y += (16 - r.Length) / 2;
            for (int s = 1; s >= 0; s--) for (int j = 0; j < r.Length; j++) for (int i = 0; i < r[j].Length; i++) { int k = Ink.IndexOf(r[j][i]); if (k >= 0) Fill(s == 1 ? 0x1a181d : dim ? 0x6a666e : Inks[k], x + i + s, y + j + s, 1, 1); }    // primero la sombra
        }
        public int[] Render()
        {
            Stone(0x3a363e, 0, 0, W, H); Bevel(0, 0, 0, 0, W, H); Bevel(0x8a8690, 0x1e1b21, 1, 1, W - 2, H - 2); Fill(0x1e1b21, Edge, Edge, W - 2 * Edge, Head - 1); int top = Edge + Head;
            if (Lines != null) for (int i = 0; i < Lines.Length; i++) { bool on = i == hover; Stone(on ? 0x5f6fa8 : 0x6f6c72, Edge, top + i * 12, W - 2 * Edge, 11); if (i == pressed) Bevel(0x2a3258, 0xa9b6ec, Edge, top + i * 12, W - 2 * Edge, 11); else Bevel(on ? 0xffffff : 0xa9a6ad, on ? 0xffffff : 0x47444a, Edge, top + i * 12, W - 2 * Edge, 11); }
            else for (int i = 0; i < Cols * Rows; i++)
                {
                    int x = Edge + i % Cols * Cell, y = top + i / Cols * Cell; Slot s = i < Slots.Count ? Slots[i] : null; bool on = i == hover && s != null, lit = s != null && s.On != null && s.On();
                    Stone(on ? 0x6f7db4 : lit ? 0x4f7a4a : s == null ? 0x45414a : 0x5d5962, x, y, Cell, Cell); Bevel(0x26232a, on ? 0xffffff : 0x8f8b95, x, y, Cell, Cell); if (on) Bevel(0xffffff, 0xffffff, x, y, Cell, Cell); if (s == null) continue;
                    int hop = on && pressed != i ? (int)Math.Round(Math.Abs(Math.Sin(clock.Elapsed.TotalSeconds * 7)) * 2) : 0, ix = x + 1 + (pressed == i ? 1 : 0), iy = y + 1 - hop + (pressed == i ? 1 : 0); bool dim = !s.Usable;
                    if (s.Px != null) { for (int j = 0; j < 16; j++) for (int q = 0; q < 16; q++) if (s.Px[j * 16 + q] >= 0) Fill(s.Px[j * 16 + q], ix + q, iy + j, 1, 1); }
                    else if (s.Swatch >= 0) { Fill(0x14141c, ix + 2, iy + 2, 12, 12); Fill(s.Swatch, ix + 3, iy + 3, 10, 10); Bevel(Shade(s.Swatch, 1.35f), Shade(s.Swatch, .65f), ix + 3, iy + 3, 10, 10); }
                    else Art(Icons.Get(s.Icon), ix, iy, dim);
                    if (s.On != null) { Fill(0x14141c, x + Cell - 6, y + 1, 5, 5); Fill(lit ? 0x7ee05a : 0x6a2a2a, x + Cell - 5, y + 2, 3, 3); }    // piloto: encendido o apagado
                }
            // ampliar sin suavizar y escribir encima
            int w = W * p, h = H * p; int[] o = new int[w * h];
            using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                Rectangle all = new Rectangle(0, 0, w, h); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y * w + x] = -16777216 | lo[y / p * W + x / p];
                BitmapData d = b.LockBits(all, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(o, 0, d.Scan0, o.Length); b.UnlockBits(d);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; if (p > 2) g.ScaleTransform(p / 2f, p / 2f); float u = Math.Min(2, p); string t = Title();
                    Put(g, t, hover >= 0 && Lines == null ? 0xffffa0 : 0xffffff, (W * u - Wide(g, t)) / 2, Edge * u + 1); if (Lines != null) for (int i = 0; i < Lines.Length; i++) Put(g, Lines[i], i == hover ? 0xffffa0 : 0xffffff, (W * u - Wide(g, Lines[i])) / 2, (top + i * 12) * u + 3);
                }
                d = b.LockBits(all, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); Marshal.Copy(d.Scan0, o, 0, o.Length); b.UnlockBits(d);
            }
            return o;
        }
        public string Title() { return hover >= 0 && Lines == null && hover < Slots.Count ? Slots[hover].Label() : Idle(); }
        float Wide(Graphics g, string s) { return g.MeasureString(s, font).Width; }
        public bool Fits(string s) { using (Bitmap b = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(b)) { g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; return Wide(g, s) <= (W - 2 * Edge) * 2 + 2; } }
        void Put(Graphics g, string s, int c, float x, float y) { x = (float)Math.Floor(x); using (SolidBrush d = new SolidBrush(Color.FromArgb(255, Color.FromArgb(Shade(c, .25f))))) g.DrawString(s, font, d, x + 1, y + 1); using (SolidBrush b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(c)))) g.DrawString(s, font, b, x, y); }
        void Draw() { drawn = clock.Elapsed.TotalSeconds; Present(Render(), W * p, H * p, at.X, at.Y); }
    }

    static class Icons
    {
        static readonly Dictionary<string, string[]> all = new Dictionary<string, string[]>();
        static void Add(string n, string rows) { all[n] = rows.Split('/'); }
        public static string[] Get(string n) { return all[n]; }
        public static bool Has(string n) { return all.ContainsKey(n); }
        static Icons()
        {
            Add("corazon", ".rrr..rrr./rrrrrrrrrr/rrwwrrrrrr/rrwrrrrrrr/rrrrrrrrrr/.rrrrrrrr./..rrrrrr../...rrrr.../....rr....");
            Add("fuego", "....r...../....rr..../..r.rrr.../..rrroor../.rrooooor./.rooyyoor./rrooyyyorr/rroyywyorr/.royywyor./..rooooor.");
            Add("truco", "...cccc.../..c....c../.c......c./.c......c./.c....w.c./.c...www../..c..wwwww/...c...w../........w./.......w..");
            Add("dormir", "......wwww/.........w/........w./bbbb...w../...b..wwww/..b......./.b......../bbbb......");
            Add("volar", "wwwwww..../wwbbbbw.../wbbbbbw.../wbbbbbw..y/wbbbbbwwyy/wwbbbwyyyy/..ww..wwyy/.wwww....y");
            Add("charla", ".wwwwwwww./wwwwwwwwww/wwkwwkwwkw/wwwwwwwwww/wwwwwwwwww/.wwwwwwww./..www...../..ww....../..w.......");
            Add("estado", "...ggg..../...gwg..../...gwg.v../...grg.v../...grg..../...grg.y../..ggrgg.../..grrrg.r./..grrrg.../...ggg....");
            Add("campana", "....yy..../...yyyy.../..yyyyyy../..ywyyyy../..ywyyyy../..yyyyyy../.yyyyyyyy./oooooooooo/....oo....");
            Add("ajustes", "...gg.gg.../.ggggggggg./.gg.....gg./ggg.....ggg/.g...d...g./.gg.....gg./ggg.....ggg/.gg.....gg./.ggggggggg./...gg.gg...");
            Add("volver", "....w...../...ww...../..wwwwwww./.wwwwwwwww/..wwwwwwww/...ww...ww/....w...ww/......wwww/......www.");
            Add("sorpresa", "..pppppp../.pp....pp./.pp....pp./......ppp./.....ppp../....pp..../....pp..../........../....pp..../....pp....");
            Add("rizo", "...cccc.../..c....c../.c......c./.c......c./.c......c./..c....c../ww.cccc.ww/.wwwwwwww.");
            Add("tonel", "..cc..cc../.c..cc..c./c...cc...c/c..c..c..c/c..c..c..c/c...cc...c/.c..cc..c./..cc..cc..");
            Add("torbellino", "oooooooooo/.rrrrrrrr./..oooooo../..yyyyyy../...oooo.../...yyyy.../....oo..../....yy....");
            Add("picado", "ww......../.ww......./..ww......./...ww...c./....ww..c./.....wwcc./......ccc./..oo.cccc./.oyyo...../..oo......");
            Add("pasada", "........../www......./.wwwww..../..wwwwwoo./.wwwwwoyyo/www...oyyyo/.......oo./..........");
            Add("cpu", ".d.d..d.d./dvvvvvvvvd/.vkkkkkkv./dvkwwwwkvd/.vkwwwwkv./.vkwwwwkv./dvkwwwwkvd/.vkkkkkkv./dvvvvvvvvd/.d.d..d.d.");
            Add("ram", "vvvvvvvvvvv/vkkvkkvkkvv/vkkvkkvkkvv/vkkvkkvkkvv/vvvvvvvvvvv/yyyy.yyyyyy");
            Add("disco", ".gggggggg./gggwwwwggg/ggwwwwwwgg/ggwwddwwgg/ggwwddwwgg/ggwwwwwwdg/gggwwwwdgg/ggggggdggg/.gggggggg.");
            Add("tempcpu", "..ggg...../..gwg.vvv./..grg.vkv./..grg.vvv./..grg...../.ggrgg..../.grrrg..../.grrrg..../..ggg.....");
            Add("tempgpu", "..ggg...../..gwg.bbbb/..grg.bkkb/..grg.bbbb/..grg..y../.ggrgg..../.grrrg..../.grrrg..../..ggg.....");
            Add("vram", "bbbbbbbbbbb/bkkkkbkkkkb/bkwwkbkwwkb/bkwwkbkwwkb/bkkkkbkkkkb/bbbbbbbbbbb/.yyyyyy....");
            Add("mudo", "r...yy..../.r.yyyy.../..ryyyyy../..yryyyy../..yyryyy../..yyyryy../.yyyyyryy./ooooooroo./....oo.r../........r.");
            Add("prueba", "...rrrr.../...rrrr.../...rrrr.../...rrrr.../....rr..../....rr..../........../....rr..../....rr....");
            Add("color", "..nnnnnn../.nrrnnyyn./nnrrnnyynn/nnnnnnnnnn/nvvnnnnbbn/nvvnnnnbbn/nnnnnn.nnn/.nppnn.nn./..nnnnnn..");
            Add("tamano", "wwww....../ww......../w.w......./w..w....../....w...../.....w..w./......w.w./.......ww./.....wwww.");
            Add("quieto", "....gg..../...g..g.../....gg..../..gggggg../....gg..../....gg..../g...gg...g/gg..gg..gg/.gggggggg./...gggg...");
            Add("libre", "gggggggggg/gbbbbbbbbg/gbbwwbbbbg/gbwwbbbbbg/gbbbbbbbbg/gbbbbbbbbg/gggggggggg/....gg..../..gggggg..");
            Add("sonido", "....wwwwww/....w....w/....w....w/....w....w/....w....w/.www..www./wwww.wwww./.ww...ww..");
            Add("inicio", "bbbb.bbbb/bbbb.bbbb/bbbb.bbbb/bbbb.bbbb/........./bbbb.bbbb/bbbb.bbbb/bbbb.bbbb/bbbb.bbbb");
            Add("salir", "rr....rr/rrr..rrr/.rrrrrr./..rrrr../..rrrr../.rrrrrr./rrr..rrr/rr....rr");
            Add("cabeza", "kkkkkkkkkk/kkkkkkkkkk/kkkkkkkkkk/kkkkkkkkkk/ppwkkkkppw/kkkkkkkkkk/kkkkkkkkkk/kkkkkkkkkk");
        }
    }
}
