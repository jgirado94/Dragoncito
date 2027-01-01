// Páginas del panel: qué hace cada casilla
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Dragoncito
{
    partial class Pet
    {
        [DllImport("user32")] static extern short GetAsyncKeyState(int k);
        Panel panel; static readonly string[] Sizes = { "pequeño", "mediano", "grande", "gigante" }, RuleIcon = { "cpu", "ram", "disco", "tempcpu", "tempgpu", "vram" }, RuleName = { "Procesador", "Memoria", "Disco", "Procesador", "Gráfica", "VRAM" }, TrickIcon = { "rizo", "tonel", "torbellino", "picado", "pasada" };

        void MakePanel()
        {
            panel = new Panel(DpiScale()); panel.Friend = delegate { return Handle; };
            panel.Idle = delegate { if (panel.Lines != null) return "Tu respuesta"; Readings q = sam.Now; return "CPU " + V(q.Cpu, "%") + (q.CpuTemp > 0 ? " · " + V(q.CpuTemp, "°C") : "") + " · RAM " + V(q.Mem, "%"); };
        }
        // Al lado del dragón, donde haya sitio, para no taparlo
        void OpenPanel()
        {
            if (panel.Open) { panel.CloseIt(); return; } panel.Turn(Main()); Rectangle a = Screen.FromPoint(new Point((int)d.X, (int)d.Y - 20)).WorkingArea; int gap = (int)(20 * r.Scale), x = (int)d.X + gap;
            if (x + panel.Area.Width > a.Right) x = (int)d.X - gap - panel.Area.Width; panel.OpenAt(x, (int)d.Y - panel.Area.Height - (int)(6 * r.Scale));
        }
        void OpenPanelAtMouse() { if (panel.Open) { panel.CloseIt(); return; } panel.Turn(Main()); Point m = Cursor.Position; panel.OpenAt(m.X - panel.Area.Width / 2, m.Y - panel.Area.Height - 12); }

        Slot Back() { return new Slot("volver", "Volver", delegate { panel.Turn(Main()); }); }
        Slot Flag(string icon, string label, string key, int def, Action<int> after)
        {
            Slot s = new Slot(icon, delegate { return label + (cfg.Get(key, def) == 1 ? ": sí" : ": no"); }, delegate { int v = 1 - cfg.Get(key, def); cfg.Set(key, v); if (after != null) after(v); }); s.On = delegate { return cfg.Get(key, def) == 1; }; return s;
        }
        List<Slot> Main()
        {
            List<Slot> l = new List<Slot>(); Func<bool> alive = delegate { return !d.Reborn; };
            Slot food = new Slot("corazon", "Dar de comer", delegate { panel.Turn(Foods()); }); food.Px = Food.All[0].Px; food.Enabled = alive; l.Add(food);
            Slot pet = new Slot("corazon", "Acariciar", delegate { d.Pet(); }); pet.Enabled = alive; l.Add(pet);
            Slot fire = new Slot("fuego", "Escupir fuego", delegate { d.Breathe(); }); fire.Enabled = alive; l.Add(fire);
            Slot trick = new Slot("truco", "Truco en el aire", delegate { panel.Turn(Tricks()); }); trick.Enabled = alive; l.Add(trick);
            Slot fly = new Slot("volar", "Ir a la otra pantalla", delegate { int f = d.Free(true); if (f < 0) { Say("Modo juego", "La otra pantalla está ocupada", false, 4); return; } d.WantSleep = false; d.FlyTo(f); panel.CloseIt(); }); fly.Enabled = delegate { return !d.Reborn && d.Areas.Count > 1; }; l.Add(fly);
            Slot sleep = new Slot("dormir", delegate { return d.WantSleep ? "Despertar" : "Dormir"; }, delegate { d.Sleep(!d.WantSleep); }); sleep.On = delegate { return d.WantSleep; }; l.Add(sleep);
            l.Add(new Slot("charla", "Charlar un rato", delegate { panel.CloseIt(); Ask(); }));
            l.Add(new Slot("estado", "Ver estado del PC", ShowStatus));
            l.Add(new Slot("campana", "Avisos", delegate { panel.Turn(Alerts()); }));
            l.Add(new Slot("ajustes", "Ajustes", delegate { panel.Turn(Settings()); }));
            return l;
        }
        List<Slot> Foods()
        {
            List<Slot> l = new List<Slot>(); l.Add(Back()); l.Add(new Slot("sorpresa", "Sorpresa", delegate { d.Feed(); }));
            // La cabeza sólo se ve entrando con Mayús pulsada
            for (int i = 0; i < Food.All.Length; i++) { int k = i; if (k >= Food.Normal && (GetAsyncKeyState(16) & 0x8000) == 0) continue; Slot s = new Slot("cabeza", Food.All[i].Name, delegate { d.Feed(k); }); s.Px = Food.All[i].Px; l.Add(s); }
            foreach (Slot s in l) if (s.Icon != "volver") s.Enabled = delegate { return !d.Reborn; }; return l;
        }
        List<Slot> Tricks()
        {
            List<Slot> l = new List<Slot>(); l.Add(Back()); l.Add(new Slot("sorpresa", "Sorpresa", delegate { d.DoTrick(-1); })); for (int i = 0; i < Dragon.Tricks; i++) { int k = i; l.Add(new Slot(TrickIcon[i], Dragon.TrickName[i], delegate { d.DoTrick(k); })); }
            foreach (Slot s in l) if (s.Icon != "volver") s.Enabled = delegate { return !d.Reborn; }; return l;
        }
        List<Slot> Alerts()
        {
            List<Slot> l = new List<Slot>(); l.Add(Back());
            for (int i = 0; i < rules.Count; i++)
            {
                Rule q = rules[i]; int k = i; Action<int> move = delegate(int s) { int j = Array.IndexOf(q.Options, (int)q.Limit); if (j < 0) { j = 0; while (j < q.Options.Length - 1 && q.Options[j] < q.Limit) j++; } else j = (j + s + q.Options.Length) % q.Options.Length; q.Limit = q.Options[j]; cfg.Set(q.Key, q.Options[j]); };
                Slot t = new Slot(RuleIcon[i], delegate { return RuleName[k] + ": desde " + q.Limit + " " + q.Unit; }, delegate { move(1); }); t.Wheel = move; l.Add(t);
            }
            Slot m = new Slot("mudo", delegate { return Muted ? "Avisos en silencio" : "Silenciar una hora"; }, delegate { bool was = Muted; muteUntil = was ? -1 : clock.Elapsed.TotalSeconds + 3600; if (!was) d.Calm(); }); m.On = delegate { return Muted; }; l.Add(m);
            l.Add(new Slot("prueba", "Probar un aviso", delegate { Alert(rules[0], 97, true); })); return l;
        }
        bool Muted { get { return clock.Elapsed.TotalSeconds < muteUntil; } }
        List<Slot> Settings()
        {
            List<Slot> l = new List<Slot>(); l.Add(Back()); l.Add(new Slot("color", "Color", delegate { panel.Turn(Colors()); }));
            Action<int> size = delegate(int s) { cfg.Set("tam", (Math.Max(0, Math.Min(3, cfg.Get("tam", 1))) + s + 4) % 4); BuildDragon(); }; Slot z = new Slot("tamano", delegate { return "Tamaño: " + Sizes[Math.Max(0, Math.Min(3, cfg.Get("tam", 1)))]; }, delegate { size(1); }); z.Wheel = size; l.Add(z);
            l.Add(Flag("quieto", "Quedarse quieto", "quieto", 0, delegate(int v) { d.Quiet = v == 1; }));
            Slot free = Flag("libre", "Principal libre", "libre", 0, null); free.Enabled = delegate { return d.Areas.Count > 1; }; l.Add(free);
            l.Add(Flag("charla", "Saludar y preguntar", "charla", 1, null)); l.Add(Flag("sonido", "Sonidos", "sonido", 1, delegate(int v) { if (v == 0) snd.Stop(); }));
            bool auto = AutoStart(); Slot w = new Slot("inicio", delegate { return "Abrir con Windows" + (auto ? ": sí" : ": no"); }, delegate { SetAuto(!auto); auto = AutoStart(); }); w.On = delegate { return auto; }; l.Add(w);
            l.Add(new Slot("salir", "Salir", delegate { Close(); })); return l;
        }
        List<Slot> Colors()
        {
            List<Slot> l = new List<Slot>(); l.Add(new Slot("volver", "Volver", delegate { panel.Turn(Settings()); }));
            for (int i = 0; i < Theme.All.Length; i++) { int k = i; Slot s = new Slot("color", Theme.All[i].Name, delegate { d.Theme = Theme.All[k]; cfg.Set("color", k); MakeIcon(); }); s.Swatch = Theme.All[i].Col[C.Skin]; s.On = delegate { return d.Theme == Theme.All[k]; }; l.Add(s); } return l;
        }
    }
}
