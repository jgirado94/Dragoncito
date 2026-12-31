// Qué pantallas están ocupadas por un juego o algo a pantalla completa
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Dragoncito
{
    public class Games
    {
        [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
        [DllImport("user32")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] static extern bool GetWindowRect(IntPtr h, out RC r);
        [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
        [DllImport("kernel32")] static extern IntPtr OpenProcess(int a, bool i, uint pid);
        [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);

        static readonly string[] Shell = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "MultitaskingViewFrame", "ForegroundStaging" };
        static readonly string[] Folders = { @"\steamapps\common\", @"\xboxgames\", @"\gog galaxy\games\" };
        // Ventana -> pantallas que ocupa. Se recuerda aunque pierda el foco, hasta que se cierra.
        readonly Dictionary<IntPtr, List<int>> seen = new Dictionary<IntPtr, List<int>>();
        HashSet<string> known = new HashSet<string>(); DateTime read = DateTime.MinValue;
        public Func<string, bool> IsGame;
        public Games() { IsGame = Known; }

        // Windows guarda la lista de los juegos que reconoce
        bool Known(string exe)
        {
            if (exe == "") return false; foreach (string f in Folders) if (exe.Contains(f)) return true;
            if ((DateTime.Now - read).TotalSeconds > 30)
            {
                read = DateTime.Now; HashSet<string> l = new HashSet<string>();
                try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore\Children")) if (k != null) foreach (string n in k.GetSubKeyNames()) using (RegistryKey c = k.OpenSubKey(n)) { string p = c.GetValue("MatchedExeFullPath") as string; if (p != null) l.Add(p.ToLowerInvariant()); } } catch { }
                known = l;
            }
            return known.Contains(exe);
        }
        static string Exe(IntPtr w)
        {
            uint pid; GetWindowThreadProcessId(w, out pid); IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return "";
            try { StringBuilder s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString().ToLowerInvariant() : ""; } finally { CloseHandle(h); }
        }
        List<int> Covered(IntPtr h, bool game)
        {
            List<int> l = new List<int>(); RC q; if (!GetWindowRect(h, out q)) return l; bool caption = (GetWindowLong(h, -16) & 0xC00000) == 0xC00000; Screen[] all = Screen.AllScreens;
            for (int i = 0; i < all.Length; i++)
            {
                Rectangle b = all[i].Bounds, w = all[i].WorkingArea;
                bool full = q.L <= b.Left && q.T <= b.Top && q.R >= b.Right && q.B >= b.Bottom && (w != b || !caption);
                bool max = game && q.L <= w.Left + 2 && q.T <= w.Top + 2 && q.R >= w.Right - 2 && q.B >= w.Bottom - 2;
                if (full || max) l.Add(i);
            }
            return l;
        }
        public void Look(IntPtr h)
        {
            if (h == IntPtr.Zero || seen.ContainsKey(h)) return; StringBuilder s = new StringBuilder(128); GetClassName(h, s, 128); if (Array.IndexOf(Shell, s.ToString()) >= 0) return;
            List<int> l = Covered(h, IsGame(Exe(h))); if (l.Count > 0) seen[h] = l;
        }
        public HashSet<int> Busy()
        {
            foreach (IntPtr h in new List<IntPtr>(seen.Keys))
            {
                int cloak; if (!IsWindow(h) || !IsWindowVisible(h) || DwmGetWindowAttribute(h, 14, out cloak, 4) == 0 && cloak != 0) { seen.Remove(h); continue; }
                bool game = IsGame(Exe(h));
                if (IsIconic(h)) { if (!game) seen.Remove(h); continue; }   // un juego minimizado sigue abierto
                List<int> l = Covered(h, game); if (l.Count > 0) seen[h] = l; else seen.Remove(h);
            }
            HashSet<int> o = new HashSet<int>(); int n = Screen.AllScreens.Length; foreach (List<int> l in seen.Values) foreach (int i in l) if (i < n) o.Add(i); return o;
        }
        public HashSet<int> Scan() { Look(GetForegroundWindow()); return Busy(); }
    }
}