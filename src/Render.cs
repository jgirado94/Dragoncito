// Motor 3D de cubos: modelo articulado con texturas pixeladas generadas por código.
using System;
using System.Collections.Generic;

namespace Dragoncito
{
    public struct Mat
    {
        public float a, b, c, tx, d, e, f, ty, g, h, i, tz;
        public static Mat Id { get { Mat m = new Mat(); m.a = m.e = m.i = 1; return m; } }
        public static Mat operator *(Mat p, Mat q)
        {
            Mat r;
            r.a = p.a * q.a + p.b * q.d + p.c * q.g; r.b = p.a * q.b + p.b * q.e + p.c * q.h; r.c = p.a * q.c + p.b * q.f + p.c * q.i;
            r.d = p.d * q.a + p.e * q.d + p.f * q.g; r.e = p.d * q.b + p.e * q.e + p.f * q.h; r.f = p.d * q.c + p.e * q.f + p.f * q.i;
            r.g = p.g * q.a + p.h * q.d + p.i * q.g; r.h = p.g * q.b + p.h * q.e + p.i * q.h; r.i = p.g * q.c + p.h * q.f + p.i * q.i;
            r.tx = p.a * q.tx + p.b * q.ty + p.c * q.tz + p.tx;
            r.ty = p.d * q.tx + p.e * q.ty + p.f * q.tz + p.ty;
            r.tz = p.g * q.tx + p.h * q.ty + p.i * q.tz + p.tz;
            return r;
        }
        const float D = (float)(Math.PI / 180);
        public Mat T(float x, float y, float z) { Mat m = Id; m.tx = x; m.ty = y; m.tz = z; return this * m; }
        public Mat S(float x, float y, float z) { Mat m = Id; m.a = x; m.e = y; m.i = z; return this * m; }
        // Z: sube el morro. Y: gira la cabeza hacia el espectador. X: ladea.
        public Mat RZ(float g) { float s = (float)Math.Sin(g * D), k = (float)Math.Cos(g * D); Mat m = Id; m.a = k; m.b = -s; m.d = s; m.e = k; return this * m; }
        public Mat RY(float g) { float s = (float)Math.Sin(g * D), k = (float)Math.Cos(g * D); Mat m = Id; m.a = k; m.c = -s; m.g = s; m.i = k; return this * m; }
        public Mat RX(float g) { float s = (float)Math.Sin(g * D), k = (float)Math.Cos(g * D); Mat m = Id; m.e = k; m.f = -s; m.h = s; m.i = k; return this * m; }
    }

    // Familias de color de las texturas (0 = transparente)
    public static class C
    {
        public const int None = 0, Skin = 1, Dark = 2, Belly = 3, Horn = 4, Membrane = 5, Bone = 6, Claw = 7,
            EyeW = 8, EyeP = 9, EyeWLow = 10, EyePLow = 11, Mouth = 12, Tooth = 13, Nostril = 14, Cheek = 15, Shine = 16, Egg = 17, EggP = 18, Crack = 19, EndA = 20, EndB = 21, EndC = 22, EndE = 23, EndF = 24, Count = 25;
    }

    public class Theme
    {
        public string Name; public int[] Col;
        Theme(string n, int skin, int dark, int belly, int horn, int mem, int bone, int claw, int iris)
        {
            Name = n;
            Col = new int[C.Count];
            Col[C.Skin] = skin; Col[C.Dark] = dark; Col[C.Belly] = belly; Col[C.Horn] = horn; Col[C.Membrane] = mem; Col[C.Bone] = bone; Col[C.Claw] = claw;
            Col[C.EyeW] = Col[C.EyeWLow] = iris; Col[C.EyeP] = Col[C.EyePLow] = 0x14141c; Col[C.Shine] = 0xffffff;
            Col[C.Mouth] = 0xa8323c; Col[C.Tooth] = 0xf6f2e4; Col[C.Nostril] = 0x1c1c24; Col[C.Cheek] = dark; Col[C.Egg] = 0xf0e2ba; Col[C.EggP] = skin; Col[C.Crack] = 0x3a2412; Col[C.EndA] = 0x1c2a4a; Col[C.EndB] = 0x2c3f6b; Col[C.EndC] = 0x121b33; Col[C.EndE] = 0x2fd6c4; Col[C.EndF] = 0xa8fff2;
        }
        public static Theme[] All = {
            new Theme("Esmeralda", 0x46b04a, 0x2c7d38, 0xe6d79a, 0xf0c24a, 0xe58a3c, 0x2c7d38, 0xf2ead2, 0xffe25a),
            new Theme("Obsidiana", 0x2b2733, 0x17141d, 0x575064, 0xa7a0b5, 0x6a34a0, 0x1b1822, 0xb9b3c6, 0xdf6bff),
            new Theme("Rubí",      0xc43a34, 0x8a2229, 0xf0bf7c, 0x3a3038, 0xf08a34, 0x7a1d26, 0x2f2830, 0xffd84a),
            new Theme("Diamante",  0x4fcfd0, 0x2a939c, 0xe4fbf6, 0xf4f7fb, 0x3f78d6, 0x23808a, 0xffffff, 0xffffff),
            new Theme("Amatista",  0x9a5fd6, 0x6a3aa6, 0xeddcf7, 0xf2d06a, 0xf08ac0, 0x5f3396, 0xf7eefc, 0x7df0d0),
            new Theme("Oro",       0xe9b93a, 0xb9821f, 0xfff0c0, 0x8a4a24, 0xd9622e, 0xa8741c, 0x5a3418, 0x58b8ff),
            new Theme("Zafiro",    0x3b66d0, 0x24408f, 0xcfe0fb, 0xf4f7fb, 0x57c8f0, 0x203a80, 0xffffff, 0xffc83a),
            new Theme("Cerezo",    0xf29ac0, 0xcc6a98, 0xfff0f4, 0xffffff, 0xd9568c, 0xb8557f, 0xffffff, 0x8a5cf0),
        };
    }

    public class Cube
    {
        public float X, Y, Z, W, H, D;
        public byte[][] Tex = new byte[6][];
        public int[] TW = new int[6], TH = new int[6];
        // gen(cara, u, v, ancho, alto) -> familia. Caras: 0 frente, 1 atrás, 2 arriba, 3 abajo, 4 y 5 lados.
        public Cube(float x, float y, float z, float w, float h, float d, Func<int, int, int, int, int, int> gen)
        {
            X = x; Y = y; Z = z; W = w; H = h; D = d;
            int iw = Dim(w), ih = Dim(h), id = Dim(d);
            for (int f = 0; f < 6; f++)
            {
                int tw = f < 2 ? id : iw, th = (f == 2 || f == 3) ? id : ih;
                TW[f] = tw; TH[f] = th; Tex[f] = new byte[tw * th];
                for (int v = 0; v < th; v++) for (int u = 0; u < tw; u++)
                    {
                        int fam = gen(f, u, v, tw, th);
                        uint n = (uint)(u * 73856093) ^ (uint)(v * 19349663) ^ (uint)(f * 83492791) ^ (uint)((int)(x * 7 + y * 13 + z * 29) * 2654435);
                        n ^= n >> 13; n *= 1274126177; n ^= n >> 16;
                        Tex[f][v * tw + u] = (byte)(fam == 0 ? 0 : fam * 4 + (int)(n & 3));
                    }
            }
        }
        static int Dim(float s) { return Math.Max(1, (int)Math.Round(s)); }
    }

    public class Pose
    {
        public const int BodyY = 0, Pitch = 1, Roll = 2, Squash = 3, NeckP = 4, NeckY = 5, HeadP = 6, HeadY = 7, HeadR = 8, Jaw = 9,
            TailP = 10, TailCurl = 11, TailY = 12, TailY2 = 13, WingUp = 14, WingSweep = 15, WingOut = 16, WingOutSweep = 17,
            Hip = 18 /*..21*/, Knee = 22 /*..25*/, YawOff = 26, WingAsym = 27, N = 28;
        public float[] V = new float[N];
        public float this[int i] { get { return V[i]; } set { V[i] = value; } }
        public void Blend(Pose from, Pose to, float k) { for (int i = 0; i < N; i++) V[i] = from.V[i] + (to.V[i] - from.V[i]) * k; }
        public void Copy(Pose o) { Array.Copy(o.V, V, N); }
    }

    public class Renderer
    {
        const int SS = 2;                       // suavizado de bordes
        public const int UW = 92, UH = 74, Ground = 12, Foot = 8;   // lienzo en unidades de modelo
        public int W, H; public float Scale;
        public int[] Out;                       // ARGB premultiplicado
        int bw, bh; int[] col; float[] dep;
        int[] pal = new int[C.Count * 4];
        public float Spin, Barrel, Turn;        // acrobacias, en grados: rizo, tonel y giro sobre sí mismo
        public float[] EyeX = new float[2], EyeY = new float[2]; public bool[] EyeOn = new bool[2];    // ojo del lado visible y el del frente
        public float MouthX, MouthY, HeadX, HeadY;  // en píxeles del lienzo
        int minX, minY, maxX, maxY;
        static readonly float CP = (float)Math.Cos(20 * Math.PI / 180), SP = (float)Math.Sin(20 * Math.PI / 180);

        static Cube body, neck, head, snout, jaw, hornA, hornB, spike, spikeS, legU, legL, armBone, membr, armBone2, membr2, ear;
        static Cube[] tail = new Cube[4]; static Cube tailTip; static Cube[][] egg = new Cube[4][]; static Cube[] ender = new Cube[8];
        public int HeadEat = -1, HeadSide = 1; public float HeadDrop;    // cubo rúnico: capas comidas (-1 = no hay)
        // Efectos: tamaño, elevación, desintegración, sombra, tinte y restos de cáscara
        public float Size = 1, Lift, Dissolve, Shadow = 1, TintA; public int Tint, Shell;

        static Renderer()
        {
            Func<int, int, int, int, int, int> skin = (f, u, v, w, h) => f == 3 ? C.Belly : ((u * 5 + v * 3) % 11 == 0 ? C.Dark : C.Skin);
            body = new Cube(-7, -4.5f, -5, 14, 9, 10, (f, u, v, w, h) =>
            {
                if (f == 3) return C.Belly;
                if (f == 0 && u > 1 && u < w - 2) return C.Belly;
                if (f >= 4 && v >= h - 2) return C.Belly;
                
                if (f == 2 && (v == h / 2 || v == h / 2 - 1)) return C.Dark;
                if (f >= 4 && v < 2 && (u + v) % 4 == 0) return C.Dark;
                return (u * 5 + v * 3) % 13 == 0 ? C.Dark : C.Skin;
            });
            neck = new Cube(-1, -2.5f, -2.5f, 8, 5, 5, (f, u, v, w, h) => f == 3 || (f >= 4 && v == h - 1) ? C.Belly : skin(f, u, v, w, h));
            head = new Cube(-3, -2, -4.5f, 8, 8, 9, (f, u, v, w, h) =>
            {
                if (f == 3) return C.Skin;
                if (f >= 4 && v >= 1 && v <= 3)
                {
                    bool low = v == 3;
                    if (u == w - 1) return v == 1 ? C.Shine : low ? C.EyePLow : C.EyeP;
                    if (u == w - 2) return low ? C.EyePLow : C.EyeP;
                    if (u == w - 3) return low ? C.EyeWLow : C.EyeW;
                }
                if (f == 0 && v >= 1 && v <= 3)
                {
                    int e = Math.Min(u, w - 1 - u);
                    if (e <= 1) return v == 1 && e == 1 ? C.Shine : v == 3 ? C.EyePLow : C.EyeP;
                    if (e == 2) return v == 3 ? C.EyeWLow : C.EyeW;
                }
                if (f >= 4 && v >= 5 && u > w - 4 && u < w - 1 && v < 7) return C.Cheek;
                if (f == 2 && u < 3 && v % 2 == 0) return C.Dark;
                return (u * 3 + v * 7) % 17 == 0 ? C.Dark : C.Skin;
            });
            snout = new Cube(5, -1, -3.5f, 5, 3, 7, (f, u, v, w, h) =>
            {
                if (f == 3) return C.Mouth;
                if (f >= 4 && v == h - 1) return u % 2 == 0 ? C.Tooth : C.Skin;
                if (f == 0 && v == h - 1) return (u == 0 || u == w - 1 || u == 2 || u == w - 3) ? C.Tooth : C.Skin;
                if (f == 0 && v == 0 && (u == 1 || u == w - 2)) return C.Nostril;
                return C.Skin;
            });
            jaw = new Cube(0, -2, -3, 7, 2, 6, (f, u, v, w, h) => f == 2 ? C.Mouth : (f == 3 ? C.Belly : (v == 0 ? C.Skin : C.Belly)));
            Func<int, int, int, int, int, int> horn = (f, u, v, w, h) => C.Horn;
            hornA = new Cube(-1, 0, -1, 2, 3, 2, horn); hornB = new Cube(-1, 0, -.75f, 1.5f, 3, 1.5f, horn);
            spike = new Cube(-1.5f, 0, -1, 3, 2, 2, horn); spikeS = new Cube(-1, 0, -.75f, 2, 1.5f, 1.5f, horn);
            ear = new Cube(-4, -1.5f, 0, 4, 4, 0, (f, u, v, w, h) => (u == 0 && (v == 0 || v == 3)) ? C.None : (v % 2 == 0 ? C.Bone : C.Membrane));
            legU = new Cube(-2, -5, -2, 4, 6, 4, skin);
            legL = new Cube(-2, -4, -2.5f, 5, 4, 5, (f, u, v, w, h) => (f == 0 && v == h - 1 && u % 2 == 0) || (f >= 4 && v == h - 1 && u == w - 1) ? C.Claw : (f == 3 ? C.Belly : v == 0 ? C.Dark : C.Skin));
            // Alas: el hueso sale hacia +z; la membrana cuelga hacia atrás (-x)
            Func<int, int, int, int, int, int> bone = (f, u, v, w, h) => C.Bone;
            armBone = new Cube(-1, -1, 0, 2, 2, 12, bone); armBone2 = new Cube(-.75f, -.75f, 0, 1.5f, 1.5f, 13, bone);
            membr = new Cube(-13, 0, 0, 13, 0, 12, (f, u, v, w, h) => v % 6 == 5 ? C.Bone : (u < 1 + (v % 6 == 2 || v % 6 == 3 ? 2 : (v % 6 == 1 || v % 6 == 4 ? 1 : 0)) ? C.None : C.Membrane));
            membr2 = new Cube(-13, 0, 0, 13, 0, 13, (f, u, v, w, h) =>
            {
                int cut = v * v / 17 + (v % 5 == 2 ? 2 : v % 5 == 1 || v % 5 == 3 ? 1 : 0);
                return u < cut ? C.None : (v % 5 == 0 ? C.Bone : C.Membrane);
            });
            // Cubo rúnico en 8 rebanadas, para poder morderla
            for (int k = 0; k < 8; k++)
            {
                int n = k; ender[k] = new Cube(k - 4, -4, -4, 1, 8, 8, (f, u, v, w, h) =>
                {
                    float ru = Math.Abs(n - 3.5f) + Math.Abs(v - 3.5f); if (f == 4 && ru >= 2 && ru < 4) return ru < 3 ? C.EndF : C.EndE;    // runa en rombo
                    if (f == 0 && n < 7 || f == 1 && n > 0) return (u + v * 3) % 7 == 0 ? C.EndE : C.EndC;    // interior mordido
                    int q = ((f >= 2 ? n : u) * 5 + (f == 2 || f == 3 ? v * 3 : v * 7) + f * 3 + v / 3 * 2) % 9; return q < 3 ? C.EndB : q < 5 ? C.EndC : C.EndA;
                });
            }
            // Huevo por capas; cada fase añade más grieta desde arriba
            int[] ew = { 10, 12, 14, 12, 10, 6, 4 }, eh = { 1, 2, 5, 3, 2, 2, 1 }, zig = { 0, 1, 1, 0, -1, -2, -1, 0, 1, 2, 1, 0, -1, 0, 1, 0 };
            for (int g = 0; g < 4; g++)
            {
                egg[g] = new Cube[ew.Length]; int y0 = 0, st = g;
                for (int k = 0; k < ew.Length; k++)
                {
                    int by = y0; float q = ew[k]; egg[g][k] = new Cube(-q / 2, by, -q / 2, q, eh[k], q, (f, u, v, w, h) =>
                    {
                        int yy = by + h - 1 - v; if (f != 2 && f != 3 && yy >= 16 - st * 5 && u - w / 2 == zig[yy & 15]) return C.Crack;
                        return (u * 7 + v * 3 + by * 5 + f) % 9 < 2 ? C.EggP : C.Egg;
                    });
                    y0 += eh[k];
                }
            }
            float[] ts = { 7, 5.5f, 4.5f, 3.5f };
            for (int k = 0; k < 4; k++) { float s = ts[k]; tail[k] = new Cube(-6, -s / 2, -s / 2, 7, s, s, (f, u, v, w, h) => f == 3 || (f >= 4 && v == h - 1) ? C.Belly : skin(f, u, v, w, h)); }
            tailTip = new Cube(-5, -.5f, -3.5f, 5, 1, 7, (f, u, v, w, h) => f == 2 || f == 3 ? (Math.Abs(v - 3) > u + 0 && Math.Abs(v - 3) > 0 ? C.None : C.Horn) : C.None);
        }

        public Renderer(float scale)
        {
            Scale = scale; W = (int)(UW * scale); H = (int)(UH * scale);
            bw = W * SS; bh = H * SS; Out = new int[W * H]; col = new int[bw * bh]; dep = new float[bw * bh];
            minX = 0; minY = 0; maxX = bw - 1; maxY = bh - 1;
        }

        static int Mul(int c, float k)
        {
            int r = Math.Min(255, (int)((c >> 16 & 255) * k)), g = Math.Min(255, (int)((c >> 8 & 255) * k)), b = Math.Min(255, (int)((c & 255) * k));
            return r << 16 | g << 8 | b;
        }
        static readonly float[] Noise = { 1f, .92f, 1.07f, .85f };

        static int Lerp(int a, int b, float k)
        {
            int r = (int)((a >> 16 & 255) * (1 - k) + (b >> 16 & 255) * k), g = (int)((a >> 8 & 255) * (1 - k) + (b >> 8 & 255) * k), l = (int)((a & 255) * (1 - k) + (b & 255) * k); return r << 16 | g << 8 | l;
        }
        public void DrawEmpty(Theme th) { Begin(th, 1, false); HeadX = W / 2f; HeadY = H - (Ground + 20) * Scale; Resolve(0); }
        public void DrawEgg(Theme th, int stage, float yaw, float tilt)
        {
            Begin(th, 1, false); Mat r = Mat.Id.T(0, Lift, 0).RZ(tilt).RY(yaw).S(Size, Size, Size); foreach (Cube q in egg[stage]) Box(r, q);
            HeadX = W / 2f; HeadY = H - (Ground + 20) * Scale; Resolve(0);
        }
        // eyes: 0 cerrados .. 1 abiertos; anger pone los ojos rojos
        void Begin(Theme th, float eyes, bool anger)
        {
            for (int f = 1; f < C.Count; f++)
            {
                int c = th.Col[f];
                if (anger && (f == C.EyeW || f == C.EyeWLow)) c = 0xff3020;
                if (eyes < .35f)
                {
                    if (f == C.EyeW || f == C.EyeP || f == C.Shine) c = th.Col[C.Skin];
                    if (f == C.EyeWLow || f == C.EyePLow) c = Mul(th.Col[C.Dark], .55f);
                }
                else if (eyes < .75f && f == C.Shine) c = th.Col[C.Skin];
                bool flat = f >= C.EyeW && f <= C.EyePLow || f == C.Shine || f == C.EndE || f == C.EndF;
                for (int n = 0; n < 4; n++) { int m = Mul(c, flat ? 1 : Noise[n]); pal[f * 4 + n] = TintA > 0 ? Lerp(m, Tint, Math.Min(1, TintA)) : m; }
            }
            // borrar sólo lo usado en el fotograma anterior
            for (int y = minY; y <= maxY; y++) { int o = y * bw + minX, l = maxX - minX + 1; if (l > 0) { Array.Clear(col, o, l); for (int x = 0; x < l; x++) dep[o + x] = -1e9f; } }
            minX = bw; minY = bh; maxX = -1; maxY = -1;
        }
        public void Draw(Pose p, float yaw, Theme th, float eyes, bool anger, float height)
        {
            Begin(th, eyes, anger);
            for (int k = 0; k < Shell; k++) Box(Mat.Id.RY(35), egg[3][k]);
            float sq = p[Pose.Squash], wide = 1 / (float)Math.Sqrt(Math.Max(.4f, sq));
            Mat root = Mat.Id.T(0, Lift, 0).RY(yaw + Turn + p[Pose.YawOff]).S(wide * Size, sq * Size, wide * Size).T(0, 13, 0).RZ(Spin).RX(Barrel).T(0, -13, 0);
            Mat b = root.T(0, 12 + p[Pose.BodyY], 0).RZ(p[Pose.Pitch]).RX(p[Pose.Roll]);
            Box(b, body);
            Box(b.T(4, 4.5f, 0), spikeS); Box(b.T(0, 4.5f, 0), spike); Box(b.T(-4, 4.5f, 0), spike);

            Mat n1 = b.T(5.5f, 2, 0).RY(p[Pose.NeckY]).RZ(p[Pose.NeckP]);
            Box(n1, neck); Box(n1.T(2, 2.5f, 0), spikeS);
            Mat hd = n1.T(6, 0, 0).RZ(p[Pose.HeadP] - p[Pose.NeckP] - p[Pose.Pitch]).RY(p[Pose.HeadY]).RX(p[Pose.HeadR]);
            Box(hd, head); Box(hd, snout);
            Box(hd.T(3.2f, -1, 0).RZ(-p[Pose.Jaw]), jaw);
            Mat m = hd.T(8.5f, -2, 0); Project(m, out MouthX, out MouthY); Project(hd.T(0, 9, 0), out HeadX, out HeadY);
            int es = hd.i * CP + hd.f * SP > 0 ? 1 : -1; Project(hd.T(3.4f, 3.5f, 4.6f * es), out EyeX[0], out EyeY[0]); EyeOn[0] = Math.Abs(hd.i * CP + hd.f * SP) > .3f; Project(hd.T(5.1f, 3.5f, -3 * es), out EyeX[1], out EyeY[1]); EyeOn[1] = hd.g * CP + hd.d * SP > .3f;
            Box(hd.T(0, 6, 0), spikeS);
            for (int s = -1; s <= 1; s += 2)
            {
                Mat hn = hd.T(-1.5f, 5.5f, 3 * s).RZ(28).RX(12 * s);
                Box(hn, hornA); Box(hn.T(0, 2.6f, 0).RZ(24), hornB);
                Box(hd.T(-2, 1.5f, 4.5f * s).RY(38 * s), ear);
            }

            Mat t = b.T(-6, 1, 0);
            for (int k = 0; k < 4; k++)
            {
                float yw = p[Pose.TailY] * (1 - k * .15f) + p[Pose.TailY2] * k * .5f;
                t = t.RY(yw).RZ((k == 0 ? p[Pose.TailP] : p[Pose.TailCurl]));
                Box(t, tail[k]);
                if (k < 3) Box(t.T(-3, tail[k].H / 2, 0), spikeS);
                t = t.T(-5.5f, 0, 0);
            }
            Box(t, tailTip);

            // patas: 0 del.izq 1 del.der 2 tras.izq 3 tras.der
            for (int k = 0; k < 4; k++)
            {
                float lx = k < 2 ? 4.5f : -4.5f, lz = (k % 2 == 0 ? 1 : -1) * 3.6f;
                Mat l = b.T(lx, -3, lz).RZ(p[Pose.Hip + k] - p[Pose.Pitch]);
                Box(l, legU); Box(l.T(0, -5, 0).RZ(p[Pose.Knee + k]), legL);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                float up = p[Pose.WingUp] + p[Pose.WingAsym] * s;
                // S con z=-1 refleja el ala para el lado contrario
                Mat w = b.T(3, 3.5f, 4 * s).S(1, 1, s).RY(p[Pose.WingSweep]).RX(-up);
                Box(w, armBone); Box(w, membr);
                Mat w2 = w.T(0, 0, 11.5f).RY(p[Pose.WingOutSweep]).RX(-p[Pose.WingOut]);
                Box(w2, armBone2); Box(w2, membr2);
            }
            if (HeadEat >= 0)
            {
                float z = 13, k = 1.3f * (.55f + .45f * Size), x = (MouthX - W / 2f) / Scale + HeadSide * (4.5f - HeadEat * .5f) * k, y = ((H - Ground * Scale - MouthY) / Scale + z * SP) / CP + HeadDrop;
                Mat e = Mat.Id.T(x, y, z).RY(-30 * HeadSide).S(k, k, k); for (int i = 0; i < 8; i++) if ((HeadSide > 0 ? i : 7 - i) >= HeadEat) Box(e, ender[i]);
            }
            Resolve(height);
        }

        void Project(Mat m, out float x, out float y)
        {
            x = W / 2f + m.tx * Scale; y = H - Ground * Scale - (m.ty * CP - m.tz * SP) * Scale;
        }

        void Box(Mat m, Cube q)
        {
            bool thin = q.H == 0, thinD = q.D == 0;
            for (int f = 0; f < 6; f++)
            {
                if (thin && f != 2) continue; if (thinD && f != 4) continue;
                float ox, oy, oz, ux = 0, uy = 0, uz = 0, vx = 0, vy = 0, vz = 0, nx = 0, ny = 0, nz = 0;
                ox = q.X; oy = q.Y + q.H; oz = q.Z;
                if (f < 2) { if (f == 0) { ox += q.W; nx = 1; } else nx = -1; uz = q.D; vy = -q.H; }
                else if (f < 4) { if (f == 3) { oy = q.Y; ny = -1; } else ny = 1; ux = q.W; vz = q.D; }
                else { if (f == 4) { oz += q.D; nz = 1; } else nz = -1; ux = q.W; vy = -q.H; }
                float wx = m.a * nx + m.b * ny + m.c * nz, wy = m.d * nx + m.e * ny + m.f * nz, wz = m.g * nx + m.h * ny + m.i * nz;
                float face = wz * CP + wy * SP;
                if (face <= 0) { if (thin || thinD) { wx = -wx; wy = -wy; wz = -wz; } else continue; }
                float il = 1f / (float)Math.Sqrt(wx * wx + wy * wy + wz * wz + 1e-9f); wx *= il; wy *= il; wz *= il;
                // luz estilo bloque: arriba clara, frente media, lados más oscuros
                float light = .70f + .34f * wy + .16f * wz + .06f * wx; if (light < .42f) light = .42f; if (light > 1.08f) light = 1.08f;
                Quad(m, ox, oy, oz, ux, uy, uz, vx, vy, vz, q.Tex[f], q.TW[f], q.TH[f], (int)(light * 256));
            }
        }

        void Quad(Mat m, float ox, float oy, float oz, float ux, float uy, float uz, float vx, float vy, float vz, byte[] tex, int tw, int th, int light)
        {
            float k = Scale * SS;
            float px = m.a * ox + m.b * oy + m.c * oz + m.tx, py = m.d * ox + m.e * oy + m.f * oz + m.ty, pz = m.g * ox + m.h * oy + m.i * oz + m.tz;
            float ax = m.a * ux + m.b * uy + m.c * uz, ay = m.d * ux + m.e * uy + m.f * uz, az = m.g * ux + m.h * uy + m.i * uz;
            float bx = m.a * vx + m.b * vy + m.c * vz, by = m.d * vx + m.e * vy + m.f * vz, bz = m.g * vx + m.h * vy + m.i * vz;
            float sx = bw / 2f + px * k, sy = bh - Ground * k - (py * CP - pz * SP) * k, sz = pz * CP + py * SP;
            float Ux = ax * k, Uy = -(ay * CP - az * SP) * k, Uz = az * CP + ay * SP;
            float Vx = bx * k, Vy = -(by * CP - bz * SP) * k, Vz = bz * CP + by * SP;
            float det = Ux * Vy - Uy * Vx; if (Math.Abs(det) < .5f) return;
            float id = 1 / det;
            int x0 = (int)Math.Floor(sx + Math.Min(0, Ux) + Math.Min(0, Vx)), x1 = (int)Math.Ceiling(sx + Math.Max(0, Ux) + Math.Max(0, Vx));
            int y0 = (int)Math.Floor(sy + Math.Min(0, Uy) + Math.Min(0, Vy)), y1 = (int)Math.Ceiling(sy + Math.Max(0, Uy) + Math.Max(0, Vy));
            if (x0 < 0) x0 = 0; if (y0 < 0) y0 = 0; if (x1 >= bw) x1 = bw - 1; if (y1 >= bh) y1 = bh - 1;
            if (x0 > x1 || y0 > y1) return;
            if (x0 < minX) minX = x0; if (x1 > maxX) maxX = x1; if (y0 < minY) minY = y0; if (y1 > maxY) maxY = y1;
            float dux = Vy * id, dvx = -Uy * id;
            for (int y = y0; y <= y1; y++)
            {
                float rx = x0 + .5f - sx, ry = y + .5f - sy;
                float u = (rx * Vy - ry * Vx) * id, v = (ry * Ux - rx * Uy) * id;
                int o = y * bw + x0;
                for (int x = x0; x <= x1; x++, o++, u += dux, v += dvx)
                {
                    if (u < 0 || v < 0 || u >= 1 || v >= 1) continue;
                    float z = sz + u * Uz + v * Vz; if (z <= dep[o]) continue;
                    int t = tex[(int)(v * th) * tw + (int)(u * tw)]; if (t == 0) continue;
                    int c = pal[t]; dep[o] = z;
                    int r = (c >> 16 & 255) * light >> 8, g = (c >> 8 & 255) * light >> 8, b = (c & 255) * light >> 8;
                    if (r > 255) r = 255; if (g > 255) g = 255; if (b > 255) b = 255;
                    col[o] = -16777216 | r << 16 | g << 8 | b;
                }
            }
        }

        void Resolve(float height)
        {
            Array.Clear(Out, 0, Out.Length);
            // sombra redonda pixelada en el suelo
            float gy = H - Ground * Scale + height; float a = (1 - height / (30 * Scale)) * Shadow;
            if (a > 0)
                for (int j = -4; j <= 4; j++) for (int i = -13; i <= 13; i++)
                    {
                        float d = i * i / 169f + j * j / 16f; if (d >= 1) continue;
                        Rect(W / 2f + i * Scale - Scale / 2, gy + j * Scale - Scale / 2, Scale, Scale, (int)((d > .6f ? 38 : 78) * a), 0);
                    }
            for (int y = minY / 2; y <= maxY / 2 && y < H; y++)
                for (int x = minX / 2; x <= maxX / 2 && x < W; x++)
                {
                    if (Dissolve > 0) { uint q = (uint)((int)(x / Scale) * 73856093) ^ (uint)((int)(y / Scale) * 19349663); q ^= q >> 13; q *= 1274126177; q ^= q >> 16; if ((q & 255) < Dissolve * 256) continue; }
                    int o = y * 2 * bw + x * 2, c0 = col[o], c1 = col[o + 1], c2 = col[o + bw], c3 = col[o + bw + 1];
                    int n = (c0 != 0 ? 1 : 0) + (c1 != 0 ? 1 : 0) + (c2 != 0 ? 1 : 0) + (c3 != 0 ? 1 : 0); if (n == 0) continue;
                    int r = (c0 >> 16 & 255) + (c1 >> 16 & 255) + (c2 >> 16 & 255) + (c3 >> 16 & 255) >> 2;
                    int g = (c0 >> 8 & 255) + (c1 >> 8 & 255) + (c2 >> 8 & 255) + (c3 >> 8 & 255) >> 2;
                    int b = (c0 & 255) + (c1 & 255) + (c2 & 255) + (c3 & 255) >> 2;
                    Over(y * W + x, n * 255 / 4, r, g, b);
                }
        }

        void Over(int o, int a, int r, int g, int b)
        {   // r,g,b ya premultiplicados
            int d = Out[o], q = 255 - a;
            if (q == 0 || d == 0) { Out[o] = a << 24 | r << 16 | g << 8 | b; return; }
            Out[o] = (a + (d >> 24 & 255) * q / 255) << 24 | (r + (d >> 16 & 255) * q / 255) << 16 | (g + (d >> 8 & 255) * q / 255) << 8 | (b + (d & 255) * q / 255);
        }

        public void Rect(float x, float y, float w, float h, int a, int rgb)
        {
            int x0 = Math.Max(0, (int)Math.Round(x)), y0 = Math.Max(0, (int)Math.Round(y)), x1 = Math.Min(W, (int)Math.Round(x + w)), y1 = Math.Min(H, (int)Math.Round(y + h));
            if (a <= 0) return; if (a > 255) a = 255;
            int r = (rgb >> 16 & 255) * a / 255, g = (rgb >> 8 & 255) * a / 255, b = (rgb & 255) * a / 255;
            for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) Over(j * W + i, a, r, g, b);
        }

        // Rayos de luz en bloques desde un punto
        public void Rays(float cx, float cy, float[] ang, int n, float len, float width, int alpha, int rgb)
        {
            for (int j = 0; j < UH; j++) for (int i = 0; i < UW; i++)
                {
                    float x = (i + .5f) * Scale - cx, y = (j + .5f) * Scale - cy, d = (float)Math.Sqrt(x * x + y * y) / Scale; if (d >= len) continue;
                    float a = (float)Math.Atan2(y, x), best = 0;
                    for (int k = 0; k < n; k++) { float q = a - ang[k]; q -= (float)(2 * Math.PI * Math.Round(q / (2 * Math.PI))); float e = 1 - Math.Abs(q) / width; if (e > best) best = e; }
                    if (best > 0) Rect(i * Scale, j * Scale, Scale, Scale, (int)(alpha * Math.Min(1, best * 1.6f) * (1 - d / len)), best > .55f ? 0xffffff : rgb);
                }
        }
        // Comida: "eaten" columnas mordidas por el lado del hocico; brillo de encantamiento
        public void Item(Food f, float cx, float cy, float px, int eaten, bool fromLeft, float t)
        {
            int w = 16, h = 16; float x0 = cx - w * px / 2, y0 = cy - h * px / 2;
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
                {
                    int c = f.Px[j * w + i]; if (c < 0) continue; int side = fromLeft ? i : w - 1 - i; if (eaten > 0 && side < eaten + (j % 4 == 1 ? 1 : j % 4 == 3 ? -1 : 0)) continue;
                    if (f.Glint) { float g = (i + j) / 32f - t * .9f; g -= (float)Math.Floor(g); if (g < .3f) c = Lerp(c, 0xb050ff, .55f * (1 - Math.Abs(g - .15f) / .15f)); }
                    Rect(x0 + i * px, y0 + j * px, px, px, 255, c);
                }
        }

        // Dibuja un icono pixelado; cada carácter busca su color en "key"
        public void Sprite(string[] rows, string key, int[] cols, float cx, float cy, float px, int alpha)
        {
            float x0 = cx - rows[0].Length * px / 2, y0 = cy - rows.Length * px / 2;
            for (int j = 0; j < rows.Length; j++) for (int i = 0; i < rows[j].Length; i++)
                { int k = key.IndexOf(rows[j][i]); if (k >= 0) Rect(x0 + i * px, y0 + j * px, px, px, alpha, cols[k]); }
        }
    }
}
