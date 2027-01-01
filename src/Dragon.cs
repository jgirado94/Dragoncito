// Comportamiento y animaciones del dragón (sin nada de Windows: se puede probar aparte)
using System;
using System.Collections.Generic;

namespace Dragoncito
{
    public enum St { Idle, Sit, Walk, Takeoff, Fly, Land, Sleep, Eat, Fire, Stretch, Shake, Happy, Alert, Drag, Fall, Dizzy, Dying, Gone, Egg, Hatch }

    public struct Area { public int L, T, R, B; public Area(int l, int t, int r, int b) { L = l; T = t; R = r; B = b; } }

    class Part { public float X, Y, VX, VY, G, Age, Life, Size; public int Kind, Col; }

    public class Dragon
    {
        public float X, Y;                 // pies, en píxeles de pantalla
        public float VX, VY;
        public St State = St.Idle; public float T; float dur = 2;
        public List<Area> Areas = new List<Area>(); public int Home;    // zona actual
        public HashSet<int> Busy = new HashSet<int>();    // zonas con un juego: no se pisan
        public Theme Theme = Theme.All[0];
        public Renderer R;
        public bool WantSleep, Quiet;       // Quiet: no pasear
        public float LookX, LookY; public bool HasLook;
        public bool Anger { get { return State == St.Alert; } }
        public float Yaw = 35; int face = 1;
        public Pose P = new Pose(); Pose from = new Pose(), goal = new Pose(); float blend = 1, blendDur = .25f;
        float time, phase, flap, eyes = 1, blinkIn = 2, swing, swingV, airTargetX, airTargetY, destX, emit, alertFor; int destHome, bites; bool landing;
        List<Part> parts = new List<Part>(); Random rnd;
        // Comida y renacimiento
        public int Meal; public int Deaths; public const float HeadChance = .03f; int pend = -1, mark; float nextMeal = 60, born = -1e9f, glint, egx;
        // Sonidos: cada marca suena cuando la animación llega a ese segundo. Se adelantan para que el golpe del audio caiga en el gesto
        public Action<string> Sound; int cue;
        struct Cue { public float At; public string Name; public Cue(float a, string n) { At = a; Name = n; } }
        static readonly Cue[] None = { },
            EatCues = { new Cue(.80f, "comer1"), new Cue(1.24f, "comer2"), new Cue(1.70f, "comer3"), new Cue(2.01f, "comer1"), new Cue(2.44f, "comer2"), new Cue(2.76f, "eructo") },    // la boca se cierra cada 0,4 s
            DieCues = { new Cue(1.09f, "muerte") },    // el segundo rugido (3,61 s) coincide con la explosión (4,7 s)
            EggCues = { new Cue(3.98f, "huevo1"), new Cue(6.46f, "huevo2"), new Cue(8.58f, "huevo3") },    // una por grieta
            DizzyCues = { new Cue(2.95f, "vomito") },    // no puede más
            HatchCues = { new Cue(0, "romper"), new Cue(1.3f, "nacer") };
        void PlayCues()
        {
            float t = State == St.Fly ? airEat : T; Cue[] q = EatT >= 0 ? EatCues : State == St.Dying ? DieCues : State == St.Dizzy ? DizzyCues : State == St.Egg ? EggCues : State == St.Hatch ? HatchCues : None;
            while (cue < q.Length && t >= q[cue].At) { if (Sound != null) Sound(q[cue].Name); cue++; }
        }
        public bool Reborn { get { return State >= St.Dying; } }

        public Dragon(Renderer r, int seed) { R = r; rnd = new Random(seed); }
        float S { get { return R.Scale; } }
        float Rnd(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
        static float Sin(double a) { return (float)Math.Sin(a); }
        static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        static float Lerp(float a, float b, float k) { return a + (b - a) * k; }
        static float Smooth(float t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
        Area A { get { if (Home >= Areas.Count) Home = 0; return Areas[Home]; } }
        public float Height { get { return Math.Max(0, A.B - Y); } }
        float Margin { get { return 24 * S; } }

        public void Go(St s, float d, float bl)
        {
            from.Copy(P); blend = 0; blendDur = bl; State = s; T = 0; dur = d; emit = 0; cue = 0; Trick = -1; airEat = tumble = -1; if (s != St.Fly) landing = false;
        }
        public void Go(St s, float d) { Go(s, d, .28f); }
        public bool OnGround { get { return State != St.Fly && State != St.Drag && State != St.Fall && State != St.Takeoff; } }

        // ---- Acrobacias ----
        public const int Loop = 0, Roll = 1, Twirl = 2, Dive = 3, Strafe = 4, Tricks = 5;
        public static readonly string[] TrickName = { "Rizo", "Tonel", "Torbellino de fuego", "Picado con llamarada", "Pasada de fuego" };
        static readonly float[] TrickDur = { 1.25f, .85f, 1.9f, 2.1f, 1.9f };
        public int Trick = -1; public float TrickT; int wantTrick = -1; float nextTrick, spin, barrel, turn, diveV; bool flame;
        public void DoTrick(int k) { if (Reborn) return; WantSleep = false; wantTrick = k < 0 ? rnd.Next(Tricks) : k; if (OnGround) FlyTo(Home); else if (State == St.Fly) landing = false; }
        bool Room(int k)
        {
            Area a = Areas[destHome]; if (Nearest(X, Y - 10) != destHome || X < a.L + 40 * S || X > a.R - 40 * S || Y > a.B - 12 * S) return false;
            if (k == Loop) return Y - 92 * S > a.T; if (k == Dive) return a.B - Y > 55 * S; return Y - 50 * S > a.T;
        }
        void StartTrick(int k)
        {
            Area a = Areas[destHome]; Trick = k; TrickT = 0; wantTrick = -1; diveV = 175 * Clamp((a.B - 10 * S - Y) / (115 * S), .4f, 1);
            if (X < a.L + 110 * S) face = 1; else if (X > a.R - 110 * S) face = -1;    // siempre hacia donde hay sitio
        }
        // Devuelve true si el truco manda sobre el movimiento
        bool MoveTrick(float dt)
        {
            if (Trick < 0) return false;
            TrickT += dt; float k = S, t = TrickT, q = Clamp(t / TrickDur[Trick], 0, 1), v = 45, h = 0; flap += dt * 13;
            if (Trick == Loop) { h = 360 * (q * .6f + .4f * Smooth(q)); v = 118; }
            else if (Trick == Roll) { barrel = 360 * Smooth(q); v = 105; }
            else if (Trick == Twirl) { turn = 720 * Smooth(q); v = 0; }
            else if (Trick == Dive) { h = -62 * Smooth(t / .3f) + 112 * Smooth((t - .95f) / .4f) - 50 * Smooth((t - 1.55f) / .5f); v = t < .3f ? 60 : diveV * (1 - .45f * Smooth((t - 1.2f) / .5f)); }
            spin = h; double g = h * Math.PI / 180; float s = 1 - (float)Math.Exp(-dt * (Trick == Loop || Trick == Dive ? 14 : 5));
            VX += (face * v * k * (float)Math.Cos(g) - VX) * s; VY += (-v * k * Sin(g) + (Trick == Twirl ? -14 * k : 0) - VY) * s; X += VX * dt; Y += VY * dt;
            Area a = Areas[destHome]; X = Clamp(X, a.L + Margin, a.R - Margin); Y = Clamp(Y, a.T + 40 * k, a.B - 4 * k);
            if (q >= 1) { Trick = -1; spin = barrel = turn = 0; nextTrick = time + Rnd(.8f, 2.4f); airTargetX = Clamp(X + face * Rnd(40, 110) * k, a.L + Margin, a.R - Margin); }
            return true;
        }
        void Settle(float dt)
        {   // si algo corta el truco, se endereza sin dar un salto
            if (Trick >= 0 || tumble >= 0) return; float e = (float)Math.Exp(-dt * 11); spin = Wrap(spin) * e; barrel = Wrap(barrel) * e; turn = Wrap(turn) * e;
        }
        static float Wrap(float a) { return a - 360 * (float)Math.Round(a / 360); }
        bool Flaming { get { return State == St.Fly && (Trick == Strafe && TrickT > .3f && TrickT < 1.65f || Trick == Twirl && TrickT > .3f && TrickT < 1.6f || Trick == Dive && TrickT > 1.0f && TrickT < 1.75f || Trick == Loop && TrickT > .25f && TrickT < 1.05f && loopFire); } }
        bool loopFire;

        // ---- Comida que cae y se caza al vuelo ----
        public bool FoodOut; public int FoodKind; public float FoodX, FoodY, FoodRot; float foodVX, foodVY, foodSpin, foodAge, airEat = -1; int foodArea;
        public float FoodPx { get { return S * (.55f + .45f * R.Size); } }
        public bool AirEating { get { return airEat >= 0; } }
        bool Hunting { get { return State == St.Fly && FoodOut && !landing && Trick < 0 && airEat < 0; } }
        float EatT { get { return State == St.Eat ? T : airEat; } }    // segundo de la comida, en tierra o en el aire; -1 si no come
        void Toss(int food)
        {
            foodArea = Busy.Contains(Nearest(X, Y - 10)) ? destHome : Nearest(X, Y - 10); Area a = Areas[foodArea]; destHome = foodArea; landing = false; wantTrick = -1;
            FoodOut = true; FoodKind = food; foodAge = 0; FoodRot = Rnd(0, 360); foodSpin = Rnd(90, 200) * (rnd.Next(2) * 2 - 1); int side = rnd.Next(3);
            if (side == 0) { FoodX = Rnd(a.L + 30 * S, a.R - 30 * S); FoodY = a.T + 6 * S; foodVX = Rnd(-14, 14) * S; foodVY = 0; }
            else { FoodX = side == 1 ? a.L + 6 * S : a.R - 6 * S; FoodY = a.T + (a.B - a.T) * Rnd(.08f, .35f); foodVX = (side == 1 ? 1 : -1) * Rnd(60, 120) * S; foodVY = -Rnd(20, 45) * S; }
        }
        void Mouth(out float x, out float y) { x = X - R.W / 2f + R.MouthX + face * 5 * FoodPx; y = Y - (R.H - Renderer.Foot * S) + R.MouthY + S; }
        void FallFood(float dt)
        {
            if (!FoodOut) return; Area a = Areas[foodArea]; foodAge += dt; if (foodAge > 60) { FoodOut = false; return; }
            float floor = a.B - 7 * FoodPx; foodVY = Math.Min(foodVY + 70 * S * dt, 34 * S); foodVX *= (float)Math.Exp(-dt * .7f); FoodX += foodVX * dt; FoodY += foodVY * dt; FoodRot += foodSpin * dt;
            if (FoodX < a.L + 6 * S && foodVX < 0 || FoodX > a.R - 6 * S && foodVX > 0) foodVX = -foodVX * .6f;
            if (FoodY > floor) { FoodY = floor; foodVY = foodVY > 12 * S ? -foodVY * .45f : 0; foodVX *= .6f; foodSpin *= .4f; }
        }
        void Hunt(float dt)
        {
            float k = S, mx, my; if (Math.Abs(FoodX - X) > 15 * k) face = FoodX > X ? 1 : -1; Mouth(out mx, out my);
            Area a = Areas[foodArea]; float dx = FoodX - mx, dy = FoodY - my; if (Y + dy > a.B - 3 * k) dy = Math.Max(0, a.B - 3 * k - Y);    // no baja más allá del suelo
            float dist = (float)Math.Sqrt(dx * dx + dy * dy) + .001f, sp = Math.Min((foodAge > 6 ? 260 : 165) * k, dist * 4.2f), s = 1 - (float)Math.Exp(-dt * 6);
            VX += (dx / dist * sp + foodVX - VX) * s; VY += (dy / dist * sp + foodVY - VY) * s; X += VX * dt; Y = Math.Min(Y + VY * dt, a.B - 2 * k); X = Clamp(X, a.L + 12 * k, a.R - 12 * k); flap += dt * 17;
            foodNear = dist; Mouth(out mx, out my); dx = FoodX - mx; dy = FoodY - my;
            if (Math.Abs(dx) < 5 * k && (Math.Abs(dy) < 5 * k || Y > a.B - 5 * k && dy > 0)) Catch();
        }
        float foodNear;
        void Catch() { FoodOut = false; Meal = FoodKind; bites = 0; cue = 0; emit = 0; airEat = .3f; nextMeal = time + Rnd(90, 240); }
        void EatFlying(float dt)
        {
            airEat += dt; float s = 1 - (float)Math.Exp(-dt * 3.5f); VX += (0 - VX) * s; VY += (Sin(time * 2.6) * 7 * S - (Height < 30 * S ? 16 * S : 0) - VY) * s; X += VX * dt; Y = Math.Min(Y + VY * dt, Areas[destHome].B - 2 * S); flap += dt * 12;
            if (airEat < 3.4f) return;
            if (Meal == Food.Head) { mark = 0; Go(St.Dying, 5.6f, .15f); return; }    // si estaba en el aire, muere allí
            airEat = -1; dur = T + Rnd(3, 6); nextTrick = time + .5f; airTargetX = X; airTargetY = Y; if (pend >= 0) { int f = pend; pend = -1; Toss(f); }
        }

        // ---- Mareo: muchas vueltas seguidas con el ratón ----
        const float DizzyAt = 28;    // radianes: casi cinco vueltas
        float whirl, whirlX, whirlY, whirlA; bool whirlOn, sick; public bool Sick { get { return sick || State == St.Dizzy; } }
        void Whirl(float x, float y, float dt)
        {
            whirl *= (float)Math.Exp(-dt * .08f); if (!whirlOn) { whirlOn = true; whirlX = x; whirlY = y; whirlA = -99; return; }
            float dx = x - whirlX, dy = y - whirlY; if (dx * dx + dy * dy < 25 * S * S) return;    // sólo cuenta tramos con recorrido
            float a = (float)Math.Atan2(dy, dx); if (whirlA > -90) { float q = a - whirlA; q -= (float)(2 * Math.PI * Math.Round(q / (2 * Math.PI))); if (Math.Abs(q) < 2.2f) whirl += q; }    // ir y volver no marea
            whirlA = a; whirlX = x; whirlY = y; if (Math.Abs(whirl) > DizzyAt) sick = true;
        }
        float Woozy { get { return Sick ? 1 : State == St.Drag ? Clamp((Math.Abs(whirl) - DizzyAt * .5f) / (DizzyAt * .5f), 0, 1) : 0; } }

        // ---- Lanzarlo: conserva el impulso, da una voltereta y sale volando ----
        float tumble = -1, tumbleDir;
        bool Throw()
        {
            float v = (float)Math.Sqrt(VX * VX + VY * VY); if (sick || v < Math.Max(350, 90 * S)) return false;
            int to = Nearest(X + VX * .35f, Y + VY * .35f - 10); destHome = Busy.Contains(to) ? Home : to; WantSleep = false; Area a = Areas[destHome];
            if (Math.Abs(VX) > 20) face = VX > 0 ? 1 : -1; destX = airTargetX = Clamp(X + VX * .8f, a.L + Margin, a.R - Margin); airTargetY = Clamp(Y + VY * .5f, a.T + (a.B - a.T) * .25f, a.T + (a.B - a.T) * .7f);
            Go(St.Fly, Rnd(7, 12), .2f); tumble = 0; tumbleDir = VY < 60 ? 1 : -1; nextTrick = time + Rnd(1.6f, 2.6f); if (pend >= 0) { int f = pend; pend = -1; Toss(f); } return true;
        }
        void Tumble(float dt)
        {
            tumble += dt; float q = Clamp(tumble / .75f, 0, 1), e = (float)Math.Exp(-dt * 1.5f); spin = tumbleDir * 360 * Smooth(q); VX *= e; VY *= e; X += VX * dt; Y += VY * dt; flap += dt * (6 + 16 * q);
            Area a = Areas[Home], b = Areas[destHome]; float l = Math.Min(a.L, b.L) + 14 * S, r = Math.Max(a.R, b.R) - 14 * S, t = b.T + 40 * S, f = b.B - 3 * S;
            if (X < l) { X = l; VX = Math.Abs(VX) * .5f; face = 1; } if (X > r) { X = r; VX = -Math.Abs(VX) * .5f; face = -1; } if (Y < t) { Y = t; VY = Math.Abs(VY) * .3f; } if (Y > f) { Y = f; VY = -Math.Abs(VY) * .5f - 30 * S; }    // rebota en los bordes
            if (q >= 1) { tumble = -1; spin = 0; }
        }

        // ---- Órdenes ----
        public int Pick() { return rnd.NextDouble() < HeadChance ? Food.Head : rnd.Next(Food.Normal); }
        public void Feed() { Feed(Pick()); }
        public void Feed(int food) { if (Reborn) return; WantSleep = false; if (FoodOut || airEat >= 0) pend = food; else if (State == St.Fly || State == St.Takeoff) Toss(food); else if (OnGround) Eat(food); else { pend = food; landing = true; } }
        void Eat(int food) { Meal = food; bites = 0; nextMeal = time + Rnd(90, 240); Go(St.Eat, 3.4f); }
        public void Pet() { if (Reborn) return; if (State == St.Sleep) { if (!WantSleep) Go(St.Stretch, 2.2f); Hearts(2); return; } if (OnGround && State != St.Alert) Go(St.Happy, 1.7f, .12f); Hearts(5); }
        public void Breathe() { if (Reborn) return; if (OnGround) Go(St.Fire, 2.6f); else if (State == St.Fly) DoTrick(Strafe); }
        public void Sleep(bool on) { WantSleep = on; if (Reborn) return; if (on) { FoodOut = false; wantTrick = -1; } if (on && State == St.Fly) StartLanding(); else if (on && OnGround) Go(St.Sleep, 1e9f, .8f); else if (!on && State == St.Sleep) Go(St.Stretch, 2.2f, .5f); }
        public void Alarm(float secs) { alertFor = secs; if (Reborn) return; if (OnGround) Go(St.Alert, secs, .15f); else if (State == St.Fly && !Busy.Contains(Nearest(X, Y - 10))) StartLanding(); }
        public void Calm() { alertFor = 0; if (State == St.Alert) Go(St.Idle, 2); }
        public void Grab() { if (Reborn) return; Go(St.Drag, 1e9f, .15f); VX = VY = whirl = 0; whirlOn = sick = false; }
        public void DragTo(float x, float y, float dt) { if (dt > 0) { VX = VX * .7f + (x - X) / dt * .3f; VY = VY * .7f + (y - Y) / dt * .3f; } X = x; Y = y; if (State == St.Drag) Whirl(x, y, dt); }
        public void Drop() { VX = Clamp(VX, -1500, 1500); VY = Clamp(VY, -1500, 1500); Home = Nearest(X, Y - 10); if (Throw()) return; Go(St.Fall, 1e9f, .2f); }
        public void FlyTo(int area) { if (Reborn || area < 0 || area >= Areas.Count) return; destHome = area; landing = false; Area a = Areas[area]; destX = Rnd(a.L + Margin, a.R - Margin); if (OnGround) Go(St.Takeoff, .42f, .12f); else if (State == St.Fly) StartAir(); }
        // Otra zona sin juego, o -1
        public int Free(bool other) { List<int> l = new List<int>(); for (int i = 0; i < Areas.Count; i++) if (!Busy.Contains(i) && !(other && i == Home)) l.Add(i); return l.Count == 0 ? -1 : l[rnd.Next(l.Count)]; }
        public void Avoid()
        {
            if (FoodOut && Busy.Contains(foodArea)) FoodOut = false; int f = Busy.Count == 0 ? -1 : Free(false); if (f < 0) return;
            if (Reborn)
            {   // el huevo no vuela: se teletransporta
                if (Busy.Contains(Home)) { Home = f; X = Rnd(A.L + Margin, A.R - Margin); Y = A.B; parts.Clear(); Portal(24); }
                return;
            }
            if (OnGround ? Busy.Contains(Home) : State == St.Fly && Busy.Contains(landing ? Home : destHome)) FlyTo(f);
        }
        public int Nearest(float x, float y)
        {
            int best = 0; float bd = 1e18f;
            for (int i = 0; i < Areas.Count; i++) { Area a = Areas[i]; float dx = Math.Max(0, Math.Max(a.L - x, x - a.R)), dy = Math.Max(0, Math.Max(a.T - y, y - a.B)); float d = dx * dx + dy * dy; if (d < bd) { bd = d; best = i; } }
            return best;
        }
        public void ResetAreas(List<Area> l)
        {
            Areas = l; FoodOut = false; Trick = -1; Home = Nearest(X, Y - 10); if (destHome >= l.Count) destHome = Home;
            if (OnGround) { X = Clamp(X, A.L + Margin, A.R - Margin); Y = A.B; }
        }

        void StartAir()
        {
            Area a = Areas[destHome]; airTargetX = destX; airTargetY = Rnd(a.T + (a.B - a.T) * .3f, a.T + (a.B - a.T) * .65f);
            Go(St.Fly, Rnd(7, 12), .25f); nextTrick = time + Rnd(.9f, 1.8f);
        }
        void StartLanding() { landing = true; Home = Nearest(X, Y - 10); airTargetX = Clamp(X + VX * .6f, A.L + Margin, A.R - Margin); }

        void Next()
        {
            if (State == St.Eat && Meal == Food.Head) { mark = 0; Go(St.Dying, 5.6f, .15f); return; }
            if (State == St.Dying) { Deaths++; mark = 0; Go(St.Gone, 9.1f); return; }     // el huevo sale 10 s después de estallar
            if (State == St.Gone) { mark = 0; egx = Yaw = 35; Go(St.Egg, 10); return; }
            if (State == St.Egg) { born = time; mark = 0; face = 1; pend = -1; glint = 0; nextMeal = time + Rnd(90, 240); Go(St.Hatch, 2.8f, .01f); return; }
            if (State == St.Hatch) { born = time; Hearts(5); Go(St.Happy, 1.7f, .12f); return; }
            if (sick) { sick = false; whirl = 0; Go(St.Dizzy, 6, .25f); return; }
            if (State == St.Dizzy) { Go(St.Shake, 1.1f, .15f); return; }    // se sacude y como nuevo
            if (alertFor > 0) { Go(St.Alert, alertFor, .15f); return; }
            if (FoodOut && !WantSleep) { FlyTo(foodArea); return; }    // la comida sigue ahí: va a por ella
            if (pend >= 0) { int f = pend; pend = -1; Eat(f); return; }
            if (WantSleep) { Go(St.Sleep, 1e9f, .8f); return; }
            if (time > nextMeal) { Eat(Pick()); return; }
            double r = rnd.NextDouble();
            if (State != St.Idle && r < .55) { Go(St.Idle, Rnd(1.5f, 4)); return; }
            r = rnd.NextDouble();
            if (Quiet) r = .52 + r * .48;
            if (r < .36) { destX = Clamp(X + Rnd(-1, 1) * 160 * S, A.L + Margin, A.R - Margin); if (Math.Abs(destX - X) > 8 * S) { face = destX > X ? 1 : -1; Go(St.Walk, 30); return; } Go(St.Sit, 4); }
            else if (r < .52) { int f = rnd.NextDouble() < .55 ? Free(true) : -1; FlyTo(f >= 0 ? f : Home); }
            else if (r < .68) Go(St.Sit, Rnd(4, 9), .45f);
            else if (r < .77) Go(St.Fire, 2.6f);
            else if (r < .86) Go(St.Stretch, 2.2f);
            else if (r < .93) Go(St.Shake, 1.1f, .1f);
            else Go(St.Idle, Rnd(3, 6));
        }

        public void Update(float dt)
        {
            if (dt > .1f) dt = .1f;
            time += dt; T += dt; if (alertFor > 0) alertFor -= dt; if (glint > 0) glint -= dt;
            FallFood(dt); Move(dt); Settle(dt); PlayCues();
            // giro 3D: siempre pasa mirando hacia el usuario
            float ty = (State == St.Sit || State == St.Eat || State == St.Alert) ? 52 : (State == St.Fly ? 24 : 35); if (face < 0) ty = 180 - ty;
            Yaw += (ty - Yaw) * (1 - (float)Math.Exp(-dt * 7));
            blinkIn -= dt; if (blinkIn < 0) blinkIn = rnd.NextDouble() < .2 ? .28f : Rnd(1.8f, 5);
            float te = State == St.Sleep || State == St.Stretch && T > .4f && T < 1.6f || State == St.Happy ? 0 : Woozy > .6f ? .6f : blinkIn < .13f ? 0 : 1;
            eyes += (te - eyes) * (1 - (float)Math.Exp(-dt * 30));
            goal = Make(); blend = Math.Min(1, blend + dt / blendDur); P.Blend(from, goal, Smooth(blend));
            Emit(dt);
            for (int i = parts.Count - 1; i >= 0; i--) { Part p = parts[i]; p.Age += dt; p.VY += p.G * dt; p.X += p.VX * dt; p.Y += p.VY * dt;
                if (p.Kind == 5)
                {   // la experiencia rebota y al final sube
                    if (p.Y > Fy - 2 * S && p.VY > 0) { p.Y = Fy - 2 * S; p.VY *= -.5f; p.VX *= .72f; }
                    if (p.X < 4 * S && p.VX < 0 || p.X > R.W - 4 * S && p.VX > 0) p.VX = -p.VX; if (p.Age > p.Life - 1) p.G = -70 * S;
                }
                if (p.Age > p.Life) parts.RemoveAt(i); }
        }

        void Move(float dt)
        {
            float k = S;
            if (State == St.Walk)
            {
                float d = destX - X, v = 17 * k; if (Math.Abs(d) < v * dt + 1) { X = destX; Next(); return; }
                X += Math.Sign(d) * v * dt * Smooth(T / .3f); phase += dt * 7.2f; Y = A.B;
            }
            else if (State == St.Takeoff) { if (T >= dur) { VY = -95 * k; VX = face * 20 * k; Dust(8); StartAir(); } }
            else if (State == St.Fly)
            {
                if (tumble >= 0) { Tumble(dt); return; }
                if (airEat >= 0) { EatFlying(dt); return; }
                if (MoveTrick(dt)) return;
                if (Hunting) { Hunt(dt); return; }
                if (!landing && T > .5f)
                {
                    if (wantTrick >= 0)
                    {
                        if (Room(wantTrick)) { StartTrick(wantTrick); return; }
                        Area w = Areas[destHome]; airTargetX = Clamp(X, w.L + 60 * k, w.R - 60 * k); airTargetY = wantTrick == Dive ? Math.Max(w.T + 55 * k, w.B - 135 * k) : Math.Min(w.B - 20 * k, Math.Max(w.T + 100 * k, w.T + (w.B - w.T) * .6f)); if (dur < T + 1) dur = T + 1;
                    }
                    else if (time > nextTrick) { int n = rnd.Next(Tricks); if (Room(n)) { loopFire = rnd.Next(2) == 0; StartTrick(n); return; } nextTrick = time + .3f; }
                }
                if (!landing && T > dur) { Home = Nearest(X, Y - 10); if (Home == destHome || T > dur + 12) StartLanding(); }
                float gx = airTargetX, gy = landing ? A.B : airTargetY;
                float dx = gx - X, dy = gy - Y, dist = (float)Math.Sqrt(dx * dx + dy * dy) + .001f;
                float sp = Math.Min((landing ? 62 : 120) * k, dist * 2.2f + (landing ? 12 * k : 0));
                if (!landing && dist < 14 * k && wantTrick < 0) { Area a = Areas[destHome]; airTargetX = Rnd(a.L + Margin, a.R - Margin); airTargetY = Rnd(a.T + (a.B - a.T) * .3f, a.B - 40 * k); }
                float s = 1 - (float)Math.Exp(-dt * 2.6f);
                VX += (dx / dist * sp - VX) * s; VY += (dy / dist * sp - VY) * s;
                X += VX * dt; Y += VY * dt; X = Clamp(X, Math.Min(A.L, Areas[destHome].L) + 10 * k, Math.Max(A.R, Areas[destHome].R) - 10 * k); if (Math.Abs(VX) > 9 * k) face = VX > 0 ? 1 : -1;
                float effort = Clamp(1 - VY / (90 * k), .55f, 1.5f);
                flap += dt * 11 * effort;
                if (landing && Y >= A.B - 1) { Y = A.B; Touch(); }
            }
            else if (State == St.Fall)
            {
                VY += 520 * k * dt; VY = Math.Min(VY, 170 * k); VX *= (float)Math.Exp(-dt * 1.4f); X += VX * dt; Y += VY * dt; flap += dt * 24;
                X = Clamp(X, A.L + Margin, A.R - Margin);
                if (Y < A.T + 36 * k && VY < 0) { Y = Math.Max(Y, Math.Min(A.T + 36 * k, A.B)); VY = 0; }
                if (Y >= A.B) { Y = A.B; Touch(); }
            }
            else if (State == St.Drag)
            {
                swingV += (-swing * 60 - swingV * 5 - Clamp(VX, -1200, 1200) * .5f) * dt; swing = Clamp(swing + swingV * dt, -50, 50); VX *= (float)Math.Exp(-dt * 8); VY *= (float)Math.Exp(-dt * 8); flap += dt * 20;
            }
            else { if (State == St.Dizzy) X = Clamp(X + Sin(T * 1.9) * 10 * S * dt * (T < 5.2f ? 1 : 0), A.L + Margin, A.R - Margin); if (State != St.Dying && !(State == St.Gone && T < 6)) Y = A.B; if (T >= dur) Next(); }    // si murió en el aire, el huevo aparece en el suelo
        }
        void Touch() { VX = VY = 0; swing = swingV = 0; Dust(12); Go(St.Land, .5f, .08f); }

        // ---- Poses ----
        Pose Stand()
        {
            Pose p = new Pose(); float br = Sin(time * 2.3);
            p[Pose.Squash] = 1 + br * .012f; p[Pose.BodyY] = 0; p[Pose.NeckP] = 48 + br * 2; p[Pose.HeadP] = 0;
            p[Pose.TailP] = 14; p[Pose.TailCurl] = -9 + br * 2; p[Pose.TailY] = Sin(time * 1.5) * 9; p[Pose.TailY2] = Sin(time * 1.5 - .9) * 14;
            Fold(p, br); return p;
        }
        static void Fold(Pose p, float br) { p[Pose.WingUp] = 62 + br * 2; p[Pose.WingSweep] = 38; p[Pose.WingOut] = -118 - br * 2; p[Pose.WingOutSweep] = 14; }
        void Look(Pose p, float amt)
        {
            float yaw, pit;
            if (HasLook)
            {
                float dx = LookX - X, dy = LookY - (Y - 24 * S); yaw = Clamp(dx * face / (6 * S), -10, 60);   // hacia atrás = gira hacia nosotros
                if (dx * face < 0) yaw = 60; else yaw = Clamp(45 - dx * face / (3 * S), 0, 45); pit = Clamp(-dy / (5 * S), -22, 34);
            }
            else { yaw = 20 + Sin(time * .7) * 28 + Sin(time * 1.9) * 6; pit = Sin(time * .9 + 1) * 9; }
            yaw *= face;    // al mirar a la izquierda el giro va al revés
            p[Pose.HeadY] += yaw * .7f * amt; p[Pose.NeckY] += yaw * .3f * amt; p[Pose.HeadP] += pit * amt; p[Pose.HeadR] += Sin(time * .55) * 5 * amt;
        }
        void SitPose(Pose p)
        {
            p[Pose.Pitch] = 24; p[Pose.BodyY] = -2.6f; p[Pose.NeckP] = 32; p[Pose.TailP] = -12; p[Pose.TailCurl] = -5; p[Pose.TailY] = 26 * face + Sin(time * 1.4) * 8;
            p[Pose.Hip + 2] = p[Pose.Hip + 3] = 62; p[Pose.Knee + 2] = p[Pose.Knee + 3] = -62; p[Pose.Hip] = p[Pose.Hip + 1] = 4; p[Pose.Knee] = p[Pose.Knee + 1] = -4;
        }

        Pose Make()
        {
            Pose p = Stand(); float t = T;
            switch (State)
            {
                case St.Idle: Look(p, 1); break;
                case St.Sit: SitPose(p); Look(p, 1); break;
                case St.Walk:
                    for (int k = 0; k < 4; k++)
                    {
                        double a = phase + (k == 0 || k == 3 ? 0 : Math.PI);
                        p[Pose.Hip + k] = Sin(a) * 30; p[Pose.Knee + k] = -Math.Max(0, Sin(a + 1.5)) * 48;
                    }
                    p[Pose.BodyY] = Math.Abs(Sin(phase + .6)) * 1.1f - .5f; p[Pose.Roll] = Sin(phase) * 4; p[Pose.Pitch] = Sin(phase * 2) * 2;
                    p[Pose.NeckP] = 42 + Sin(phase * 2 + .8) * 5; p[Pose.HeadP] = Sin(phase * 2 + 2) * 3; p[Pose.HeadR] = -Sin(phase) * 4; p[Pose.TailY] = Sin(phase) * 15; p[Pose.TailY2] = Sin(phase - 1) * 20;
                    p[Pose.WingUp] += Sin(phase * 2) * 4; break;
                case St.Takeoff:
                    {
                        float c = Smooth(t / .24f), j = Smooth((t - .26f) / .16f);
                        p[Pose.Squash] = 1 - .2f * c + .36f * j; p[Pose.BodyY] = -2.5f * c + 6 * j; p[Pose.Pitch] = -6 * c + 26 * j; p[Pose.NeckP] = 25 + 20 * j;
                        for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = 22 * c - 45 * j; p[Pose.Knee + k] = -40 * c + 30 * j; }
                        p[Pose.WingUp] = 62 + 8 * c - 90 * j; p[Pose.WingSweep] = 38 - 30 * c; p[Pose.WingOut] = -118 + 125 * c - 30 * j; p[Pose.WingOutSweep] = 5; break;
                    }
                case St.Fly:
                    {
                        float vy = VY / (60 * S), vx = Math.Abs(VX) / (100 * S); bool glide = !landing && VY > 8 * S && vx > .35f;
                        float amp = glide ? 7 : 1;
                        float up = Sin(flap);
                        p[Pose.WingUp] = glide ? 14 + up * amp : 8 + up * 48; p[Pose.WingOut] = glide ? -10 : Sin(flap - 1.0) * 42 - 8;
                        p[Pose.WingSweep] = 8 + 14 * vx; p[Pose.WingOutSweep] = 10 + 10 * vx;
                        p[Pose.BodyY] = 2 - (glide ? 0 : Sin(flap - .5) * 2.4f); p[Pose.Pitch] = Clamp(-vy * 16, -18, 24) + (landing ? 20 * (1 - Clamp(Height / (40 * S), 0, 1)) : 0) + 4;
                        p[Pose.NeckP] = 24 - 12 * vx + Sin(flap - .9) * 5; p[Pose.HeadP] = Clamp(-vy * 10, -14, 14); p[Pose.Roll] = Sin(time * 1.3) * 6;
                        for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = (landing && Height < 26 * S) ? 14 : -52 - 6 * Sin(flap * .5 + k); p[Pose.Knee + k] = (landing && Height < 26 * S) ? -8 : 34; }
                        p[Pose.TailP] = 2 - vy * 8; p[Pose.TailCurl] = Sin(flap - 1.6) * 7; p[Pose.TailY] = Sin(time * 2.1) * 8; p[Pose.TailY2] = Sin(time * 2.1 - 1) * 13;
                        if (Trick >= 0)
                        {
                            float q = TrickT, on = Smooth(q / .2f) * (1 - Smooth((q - TrickDur[Trick] + .25f) / .25f)); p[Pose.Pitch] = 4; p[Pose.Roll] = 0; p[Pose.HeadP] = 0; p[Pose.TailY] *= 1 - on;
                            for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = -58; p[Pose.Knee + k] = 38; }
                            if (Trick == Roll) { p[Pose.WingUp] = Lerp(p[Pose.WingUp], 12, on); p[Pose.WingOut] = Lerp(p[Pose.WingOut], -55, on); p[Pose.WingSweep] = 30 * on; }
                            else if (Trick == Dive) { float f = Smooth((q - .1f) / .25f) * (1 - Smooth((q - .95f) / .25f)); p[Pose.WingUp] = Lerp(p[Pose.WingUp], 40, f); p[Pose.WingOut] = Lerp(p[Pose.WingOut], -95, f); p[Pose.WingSweep] = Lerp(p[Pose.WingSweep], 48, f); p[Pose.NeckP] = Lerp(p[Pose.NeckP], 4, f); }
                            else if (Trick == Twirl) { p[Pose.WingUp] = Lerp(p[Pose.WingUp], 16 + up * 14, on); p[Pose.WingOut] = Lerp(p[Pose.WingOut], 6, on); p[Pose.TailCurl] = 10 * on; }
                            else if (Trick == Loop) { p[Pose.TailCurl] = 9 * on; p[Pose.NeckP] = Lerp(p[Pose.NeckP], 34, on); }
                        }
                        if (Flaming) { p[Pose.Jaw] = 36; p[Pose.NeckP] = Math.Min(p[Pose.NeckP], 16); p[Pose.HeadP] = -3 + Sin(time * 34) * 1.6f; }
                        if (Hunting) { float n = 1 - Smooth(foodNear / (55 * S)); p[Pose.Jaw] = 38 * n; p[Pose.HeadP] += Clamp((Y - 24 * S - FoodY) / (4 * S), -20, 24); }
                        if (airEat >= 0) { float bt = airEat > .5f && airEat < 2.5f ? Math.Abs(Sin((airEat - .5) * 7.8)) : airEat <= .5f ? 1 - Smooth((airEat - .3f) * 5) : 0; p[Pose.Jaw] = 26 * bt; p[Pose.HeadP] = -4 + 9 * bt; p[Pose.NeckP] = 30 + 5 * bt; p[Pose.Pitch] = 12; }
                        break;
                    }
                case St.Land:
                    {
                        float q = (float)Math.Exp(-t * 7) * (float)Math.Cos(t * 17); p[Pose.Squash] = 1 - .3f * q; p[Pose.BodyY] = -1.6f * q;
                        for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = 16 * q; p[Pose.Knee + k] = -28 * Math.Max(0, q); }
                        float o = 1 - Smooth(t / .45f); p[Pose.WingUp] -= 30 * o; p[Pose.WingOut] += 105 * o; break;
                    }
                case St.Sleep:
                    {
                        float br = Sin(time * 1.25); p[Pose.BodyY] = -6.6f; p[Pose.Squash] = 1 + br * .035f; p[Pose.NeckP] = -16; p[Pose.NeckY] = 38 * face; p[Pose.HeadY] = 22 * face; p[Pose.HeadP] = -2; p[Pose.HeadR] = 0;
                        for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = k < 2 ? 74 : 80; p[Pose.Knee + k] = k < 2 ? -70 : -80; }
                        p[Pose.TailP] = 4; p[Pose.TailCurl] = 0; p[Pose.TailY] = -34 * face; p[Pose.TailY2] = -26 * face; p[Pose.WingUp] = 34 + br * 4; p[Pose.WingOut] = -96 - br * 3; break;
                    }
                case St.Eat:
                    {
                        SitPose(p); float bite = t > .5f && t < 2.5f ? Math.Abs(Sin((t - .5) * 7.8)) : 0;
                        p[Pose.Jaw] = 26 * bite; p[Pose.HeadP] = -4 + 9 * bite; p[Pose.NeckP] = 26 + 5 * bite; p[Pose.TailY2] = Sin(time * 8) * 16; if (t > 2.6f) p[Pose.HeadP] = 12 * Smooth((t - 2.6f) * 4); break;
                    }
                case St.Fire:
                    {
                        float i = Smooth(t / .55f), f = Smooth((t - .6f) / .15f) * (1 - Smooth((t - 2.1f) / .35f)); i *= 1 - Smooth((t - .6f) / .15f);
                        p[Pose.Squash] = 1 + .07f * i; p[Pose.NeckP] = 48 + 26 * i - 32 * f; p[Pose.HeadP] = 20 * i - 3 * f + Sin(time * 34) * 1.6f * f; p[Pose.Jaw] = 6 * i + 36 * f; p[Pose.Pitch] = 8 * i - 7 * f;
                        p[Pose.WingUp] = 62 - 26 * f; p[Pose.WingOut] = -118 + 90 * f + Sin(time * 26) * 4 * f; p[Pose.WingSweep] = 38 - 12 * f; p[Pose.TailP] = 14 + 16 * f; break;
                    }
                case St.Stretch:
                    {
                        float s = Smooth(t / .6f) * (1 - Smooth((t - 1.5f) / .6f)); p[Pose.Pitch] = -15 * s; p[Pose.BodyY] = -1.4f * s; p[Pose.NeckP] = 48 + 8 * s; p[Pose.HeadP] = 24 * s; p[Pose.Jaw] = 40 * s;
                        p[Pose.Hip] = p[Pose.Hip + 1] = 46 * s; p[Pose.Knee] = p[Pose.Knee + 1] = -30 * s; p[Pose.WingUp] = 62 - 12 * s; p[Pose.WingOut] = -118 + 125 * s; p[Pose.WingSweep] = 38 - 28 * s; p[Pose.TailP] = 14 + 22 * s; p[Pose.TailCurl] = -9 + 16 * s; break;
                    }
                case St.Shake:
                    {
                        float e = Sin(Math.PI * Clamp(t / dur, 0, 1)), q = Sin(t * 42); p[Pose.Roll] = q * 13 * e; p[Pose.HeadR] = Sin(t * 42 + 1) * 24 * e; p[Pose.TailY] = Sin(t * 42 - 1) * 24 * e; p[Pose.WingAsym] = q * 12 * e; p[Pose.WingOut] = -118 + 26 * e; break;
                    }
                case St.Happy:
                    {
                        float c = t / dur * 3, h = Math.Abs(Sin(c * Math.PI)); p[Pose.BodyY] = h * 7; p[Pose.Squash] = .86f + .22f * h; p[Pose.HeadP] = 14; p[Pose.Jaw] = 14; p[Pose.WingOut] = -45 + Sin(t * 36) * 30; p[Pose.WingUp] = 42 + Sin(t * 36) * 22; p[Pose.WingSweep] = 22;
                        for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = (k < 2 ? 26 : -26) * h; } p[Pose.TailY2] = Sin(t * 20) * 24; p[Pose.HeadR] = Sin(c * Math.PI) * 12; break;
                    }
                case St.Alert:
                    {
                        float roar = Smooth(Sin(t * 3.2) * 1.6f), st = Math.Max(0, Sin(t * 6.4)); p[Pose.Pitch] = 9 + 5 * roar; p[Pose.NeckP] = 56 - 20 * roar; p[Pose.HeadP] = 12 * roar - 3; p[Pose.Jaw] = 38 * roar; p[Pose.HeadR] = Sin(t * 40) * 3 * roar;
                        p[Pose.WingUp] = 34 + Sin(t * 13) * 11; p[Pose.WingOut] = 4 + Sin(t * 13 - .9) * 16; p[Pose.WingSweep] = 12; p[Pose.TailP] = 26; p[Pose.TailY2] = Sin(t * 13) * 26; p[Pose.Hip] = 36 * st; p[Pose.Knee] = -40 * st; break;
                    }
                case St.Dizzy:
                    {
                        float e = Smooth(t / .4f) * (1 - Smooth((t - 5.3f) / .6f)), g = Smooth((t - 2.5f) / .35f) * (1 - Smooth((t - 3.0f) / .15f)), b = Smooth((t - 3.0f) / .12f) * (1 - Smooth((t - 3.6f) / .3f)); e *= 1 - .6f * Math.Max(g, b);
                        p[Pose.Roll] = Sin(t * 3.1) * 13 * e; p[Pose.Pitch] = Sin(t * 2.3 + 1) * 6 * e + 6 * g - 9 * b; p[Pose.BodyY] = -1.4f * e - 1.2f * b; p[Pose.Squash] = 1 - .1f * g + .05f * b;
                        p[Pose.HeadR] = Sin(t * 4.2) * 20 * e; p[Pose.HeadY] = Sin(t * 4.2 + 1.57) * 24 * e; p[Pose.HeadP] = Sin(t * 4.2) * 12 * e + 16 * g - 14 * b; p[Pose.NeckP] = 44 + 14 * g - 34 * b; p[Pose.Jaw] = 9 * e + 40 * b;
                        for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = (k < 2 ? 10 : -10) * e + Sin(t * 3.1 + k * 1.7) * 11 * e; p[Pose.Knee + k] = -8 * e - Math.Max(0, Sin(t * 3.1 + k * 1.7)) * 14 * e; }
                        p[Pose.WingUp] = Lerp(p[Pose.WingUp], 22 + Sin(t * 3.1) * 12, e); p[Pose.WingOut] = Lerp(p[Pose.WingOut], -72, e); p[Pose.WingAsym] = Sin(t * 3.1) * 9 * e; p[Pose.TailP] = 14 - 30 * e; p[Pose.TailY2] = Sin(t * 2.2) * 26 * e; break;
                    }
                case St.Dying:
                    {
                        float c = 1 - Smooth((t - .7f) / .5f), j = Smooth((t - .9f) / 2.6f), sh = Sin(t * 46) * (1 + 3 * j);
                        p[Pose.Roll] = Sin(t * 30) * 9 * c + sh; p[Pose.NeckP] = 48 - 34 * c * Math.Abs(Sin(t * 9)) + 26 * j; p[Pose.HeadP] = 46 * j; p[Pose.Jaw] = 30 * Math.Abs(Sin(t * 9)) * c + 40 * j; p[Pose.HeadR] = sh * 2;
                        p[Pose.Pitch] = 24 * j; p[Pose.YawOff] = Sin(t * 1.7) * 34 * j; p[Pose.WingUp] = 62 - 34 * j + Sin(t * 15) * 16 * j; p[Pose.WingOut] = -118 + 120 * j + Sin(t * 15 - 1) * 14 * j; p[Pose.WingSweep] = 38 - 28 * j;
                        for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = (k < 2 ? -26 : -40) * j + sh; p[Pose.Knee + k] = 22 * j; } p[Pose.TailP] = 14 - 34 * j; p[Pose.TailCurl] = -9 - 6 * j; p[Pose.TailY2] = Sin(t * 12) * 22; break;
                    }
                case St.Hatch:
                    {
                        float o = Smooth((t - 1.3f) / .4f), h = Math.Abs(Sin((t - 1.3) * 5)) * o; Look(p, .6f); p[Pose.NeckP] = 74 - 24 * o; p[Pose.HeadR] += Sin(t * 13) * 10 * (1 - o); p[Pose.Jaw] = 18 * Math.Abs(Sin(t * 8)); p[Pose.BodyY] = 4 * h; p[Pose.Squash] = .9f + .16f * h;
                        p[Pose.WingOut] = -118 + 80 * o + Sin(t * 34) * 22 * o; p[Pose.WingUp] = 52 + Sin(t * 34) * 14 * o; break;
                    }
                case St.Drag:
                    p[Pose.HeadR] = Sin(time * 7) * 26 * Woozy; p[Pose.HeadY] = Sin(time * 7 + 1.57) * 22 * Woozy;
                    p[Pose.Pitch] = 16 + Clamp(swing * face, -40, 40); p[Pose.BodyY] = 3; for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = Sin(time * 11 + k * 1.6) * 24 - swing * face * .5f; p[Pose.Knee + k] = -14 + Sin(time * 11 + k * 1.6 - 1) * 20; }
                    p[Pose.WingUp] = 34 + Sin(flap) * 28; p[Pose.WingOut] = -30 + Sin(flap - 1) * 34; p[Pose.WingSweep] = 18; p[Pose.Jaw] = 14; p[Pose.TailP] = 34; p[Pose.TailCurl] = 9; p[Pose.HeadP] = 8; break;
                case St.Fall:
                    p[Pose.Pitch] = -8; p[Pose.BodyY] = 2; p[Pose.WingUp] = 34 + Sin(flap) * 40; p[Pose.WingOut] = Sin(flap - 1) * 36; p[Pose.WingSweep] = 8; p[Pose.Jaw] = 20; for (int k = 0; k < 4; k++) { p[Pose.Hip + k] = (k < 2 ? 34 : -34); p[Pose.Knee + k] = -10; } p[Pose.TailP] = -22; p[Pose.TailCurl] = -14; break;
            }
            return p;
        }

        // ---- Partículas cuadradas ----
        void Add(int kind, float x, float y, float vx, float vy, float g, float life, float size, int col) { if (parts.Count > 160) return; Part p = new Part(); p.Kind = kind; p.X = x; p.Y = y; p.VX = vx; p.VY = vy; p.G = g; p.Life = life; p.Size = size; p.Col = col; parts.Add(p); }
        float Fx { get { return R.W / 2f; } } float Fy { get { return R.H - Renderer.Ground * S; } }
        void Dust(int n) { for (int i = 0; i < n; i++) { float d = Rnd(-1, 1); Add(0, Fx + d * 11 * S, Fy + Rnd(-1, 2) * S, d * 26 * S, Rnd(-16, -3) * S, 26 * S, Rnd(.35f, .7f), Rnd(1, 2.4f) * S, rnd.Next(2) == 0 ? 0xc9c2b4 : 0xa79f90); } }
        void Hearts(int n) { for (int i = 0; i < n; i++) Add(1, R.HeadX + Rnd(-9, 9) * S, R.HeadY + Rnd(-1, 7) * S, Rnd(-3, 3) * S, Rnd(-13, -7) * S, 0, Rnd(.9f, 1.5f), S * .9f, 0); }
        static readonly int[] Purple = { 0xf2a8ff, 0xc83cf0, 0x8a2fd0, 0x4a1a78 };
        float MidY { get { return Fy - 15 * S; } }
        void Portal(int n) { for (int i = 0; i < n; i++) { double a = rnd.NextDouble() * 6.283; float d = Rnd(6, 26) * S; Add(0, Fx + (float)Math.Cos(a) * d, Fy - 8 * S + Sin(a) * d * .6f, -(float)Math.Cos(a) * d * .8f, -Sin(a) * d * .5f, 0, Rnd(.6f, 1.1f), Rnd(1, 2.2f) * S, Purple[rnd.Next(4)]); } }
        void Burst(int n, float v, int[] cols, float y) { for (int i = 0; i < n; i++) { double a = rnd.NextDouble() * 6.283; float q = Rnd(.25f, 1) * v * S; Add(0, Fx, y, (float)Math.Cos(a) * q, Sin(a) * q, 30 * S, Rnd(.5f, 1.2f), Rnd(1.2f, 3.2f) * S, cols[rnd.Next(cols.Length)]); } }
        void Xp(int n, float v) { for (int i = 0; i < n; i++) Add(5, Fx + Rnd(-5, 5) * S, MidY - R.Lift * S, Rnd(-1, 1) * v * S, Rnd(-1, -.2f) * v * S, 95 * S, Rnd(3.6f, 5.4f), Rnd(.55f, .95f) * S, 0); }
        static readonly int[] Shard = { 0xf3e7c4, 0xe0cc98, 0xc9a45e, 0xfffbe8 };
        // Efectos de morir, huevo y nacer
        void Rebirth()
        {
            if (State == St.Dying)
            {
                if (T < 1 && emit > .05f) { emit = 0; Add(0, R.MouthX, R.MouthY, Rnd(-14, 14) * S, Rnd(-16, 2) * S, 20 * S, .7f, Rnd(1, 2) * S, Purple[rnd.Next(4)]); }
                else if (T >= 1 && T < 4.7f && emit > .13f - T * .02f) { emit = 0; Burst(2, 34, Purple, MidY - R.Lift * S); if (T > 2.6f) Xp(1, 34); }
                if (mark == 0 && T >= 4.7f) { mark = 1; Burst(46, 74, new[] { 0xffffff, 0xf2a8ff, 0xc83cf0, 0x2b2733 }, MidY - R.Lift * S); Xp(24, 62); }
            }
            else if (State == St.Gone) { if (T > dur - 2.2f && emit > .05f) { emit = 0; Portal(2); } }
            else if (State == St.Egg)
            {
                if (mark == 0) { mark = 1; Portal(20); } if (mark == 1 && T > .32f) { mark = 2; Dust(8); }
                if (mark - 2 < Stage) { mark++; Burst(12, 32, Shard, Fy - 13 * S); }
                if (emit > .35f - T * .025f) { emit = 0; Portal(1); }
            }
            else { if (mark == 0) { mark = 1; Burst(34, 60, Shard, Fy - 12 * S); } if (mark == 1 && T > 1.3f) { mark = 2; Burst(24, 46, Shard, Fy - 5 * S); Dust(8); } }
        }
        int Stage { get { return T < 4 ? 0 : T < 6.5f ? 1 : T < 8.6f ? 2 : 3; } }
        static readonly int[] Queasy = { 0xb6e24a, 0x8fc63a, 0xdcf58a, 0x6fa62e };
        static readonly string[] Star = { "..y..", ".ywy.", "ywwwy", ".ywy.", "..y.." };
        static readonly string[] Spiral = { "kkkkk", "wwwwk", "kkkwk", "kwwwk", "kkkkk" };
        void Giddy(float w)
        {   // ojos en espiral y estrellas dando vueltas a la cabeza
            int turns = (int)(time * 7) % 4; string[] s = new string[5]; for (int j = 0; j < 5; j++) { char[] c = new char[5]; for (int i = 0; i < 5; i++) c[i] = turns == 0 ? Spiral[j][i] : turns == 1 ? Spiral[4 - i][j] : turns == 2 ? Spiral[4 - j][4 - i] : Spiral[i][4 - j]; s[j] = new string(c); }
            if (w > .6f) for (int k = 0; k < 2; k++) if (R.EyeOn[k]) R.Sprite(s, "kw", new[] { 0x14141c, 0xffffff }, R.EyeX[k], R.EyeY[k], S * .72f * R.Size, 255);
            for (int k = 0; k < 4; k++) { double a = time * 5 + k * Math.PI / 2; float z = Sin(a); R.Sprite(Star, "yw", new[] { 0xffc928, 0xfff6c0 }, R.HeadX + (float)Math.Cos(a) * 13 * S * R.Size, R.HeadY + (1 + z * 3.4f) * S * R.Size, S * (.62f + .16f * z) * (.5f + .5f * R.Size), (int)((z < 0 ? 170 : 255) * w)); }
        }
        static readonly int[] FireCols = { 0xfff6c0, 0xffd23a, 0xff9a1f, 0xf0541a };
        void Emit(float dt)
        {
            emit += dt; if (Reborn) { Rebirth(); return; } float dir = (float)Math.Cos(Yaw * Math.PI / 180), dz = (float)Math.Sin(Yaw * Math.PI / 180) * .34f;
            if (State == St.Fire && T > .68f && T < 2.15f) while (emit > .011f) { emit -= .011f; float v = Rnd(42, 66) * S; Add(2, R.MouthX, R.MouthY, dir * v + Rnd(-5, 5) * S, dz * v + Rnd(-8, 5) * S, -22 * S, Rnd(.28f, .55f), Rnd(1.6f, 3) * S, 0); }
            else if (State == St.Sleep && T > 1.2f && emit > 1.5f) { emit = 0; Add(3, R.HeadX, R.HeadY + 3 * S, 4 * S * face, -7 * S, 0, 2.4f, S, 0); }
            else if (EatT > .5f && EatT < 2.5f) { if (emit < .09f) goto fin; emit = 0; Add(0, R.MouthX + Rnd(-2, 2) * S, R.MouthY, Rnd(-14, 14) * S, Rnd(-18, -6) * S, 70 * S, .5f, 1.1f * S, Food.All[Meal].Cols[rnd.Next(Food.All[Meal].Cols.Length)]); }
            else if (Flaming)
            {
                if (!flame) { flame = true; emit = 0; } double sg = spin * Math.PI / 180, yg = (Yaw + turn) * Math.PI / 180; float fx = (float)(Math.Cos(sg) * Math.Cos(yg)), fy = (float)(-Math.Sin(sg) * .94 + Math.Cos(sg) * Math.Sin(yg) * .34);
                while (emit > .009f) { emit -= .009f; float v = Rnd(42, 68) * S; Add(2, R.MouthX, R.MouthY, fx * v + Rnd(-6, 6) * S, fy * v + Rnd(-6, 6) * S, -18 * S, Rnd(.28f, .55f), Rnd(1.6f, 3.2f) * S, 0); }
            }
            else if (State == St.Alert && emit > .07f) { emit = 0; Add(4, R.MouthX + Rnd(-2, 2) * S, R.MouthY - 3 * S, dir * Rnd(4, 14) * S, Rnd(-15, -8) * S, 0, .8f, Rnd(1.2f, 2.4f) * S, 0); }
            else if (State == St.Dizzy && T > 3.05f && T < 3.55f && emit > .03f) { emit = 0; for (int i = 0; i < 2; i++) Add(0, R.MouthX + Rnd(-1, 1) * S, R.MouthY, dir * Rnd(8, 30) * S, dz * 20 * S + Rnd(-10, 4) * S, 75 * S, .75f, Rnd(1.1f, 2.4f) * S, Queasy[rnd.Next(4)]); }
            else if (State == St.Dizzy && T < 2.6f && emit > .4f) { emit = 0; Add(0, R.MouthX + Rnd(-3, 3) * S, R.MouthY - 3 * S, Rnd(-4, 4) * S, -10 * S, 0, .8f, Rnd(1, 1.8f) * S, Queasy[rnd.Next(4)]); }
            else if (State == St.Walk && emit > .43f) { emit = 0; Add(0, Fx - dir * 8 * S, Fy, -dir * 7 * S, -6 * S, 14 * S, .4f, 1.3f * S, 0xb5ad9e); }
            else if (emit > 5) emit = 0;
        fin: if (!Flaming) flame = false;
            if (bites == 0 && EatT > 2.6f) { bites = 1; if (Meal == Food.Head) Portal(18); else Hearts(6); if (Meal == Food.Apple) { glint = 9; Burst(26, 34, new[] { 0xffe978, 0xf4c62c, 0xb050ff, 0xffffff }, MidY); } }
            if (glint > 0 && emit > .16f && State != St.Fire) { emit = 0; Add(0, Fx + Rnd(-16, 16) * S, Fy - Rnd(2, 30) * S, 0, -9 * S, 0, .8f, 1.2f * S, rnd.Next(2) == 0 ? 0xffe978 : 0xc87aff); }
        }

        static readonly string[] Heart = { ".kk.kk.", "krrkrrk", "krwrrrk", "krrrrrk", ".krrrk.", "..krk..", "...k..." };
        static readonly string[] Zed = { "wwww", "..w.", ".w..", "wwww" };
        static readonly string[] Bang = { "kkkk", "krrk", "krrk", "krrk", "krrk", "kkkk", "krrk", "kkkk" };
        static readonly string[] Orb = { ".kkk.", "kgygk", "kywyk", "kgygk", ".kkk." };
        static readonly float[] RayAng = { .4f, 3.6f, 5.3f, 2.1f, 1.2f, 4.4f, 6f, 2.9f, .9f, 5f, 3.2f, 1.7f };

        public void Render()
        {
            R.Size = State == St.Hatch ? .26f + .24f * Smooth((T - 1.2f) / .5f) : Clamp(.5f + .5f * (time - born) / 60, .5f, 1);    // la cría crece en un minuto
            R.Spin = spin; R.Barrel = barrel; R.Turn = turn; R.Lift = R.Dissolve = R.TintA = 0; R.Shadow = 1; R.Shell = 0;
            if (glint > 0) { R.Tint = 0xb050ff; R.TintA = Math.Min(1, glint) * (.16f + .16f * Sin(time * 5)); }
            if (State == St.Fly) R.Lift = 11 * Math.Min(1, 1.4f * Math.Abs(Sin(spin * Math.PI / 360))) + 7 * Math.Abs(Sin(barrel * Math.PI / 360));    // sitio para la cola y las alas al girar
            float wz = Reborn ? 0 : State == St.Dizzy ? 1 - Smooth((T - 5.2f) / .6f) : Woozy; if (wz > 0) { R.Tint = 0xa6d63c; R.TintA = .34f * wz * (State == St.Dizzy ? 1 - Smooth((T - 3.4f) / 1.8f) : 1); }    // se pone verde
            float e = EatT; bool bite = e >= 0 && e < 2.5f; float drop = State == St.Eat ? (1 - Smooth(T / .3f)) * 14 : 0;
            R.HeadEat = bite && Meal == Food.Head ? (e < .5f ? 0 : Math.Min(7, 1 + (int)((e - .5f) / .29f))) : -1; R.HeadDrop = drop; R.HeadSide = face;
            if (State == St.Dying && T < 4.75f)
            {
                float j = Smooth((T - .9f) / 2.8f); R.Lift = 11 * j; R.Shadow = 1 - .7f * j; R.Dissolve = Clamp((T - 2.8f) / 2.1f, 0, .9f);
                if (T < 1.1f) { R.Tint = 0xff2a2a; R.TintA = (int)(T * 7) % 2 == 0 ? .5f : 0; } else { R.Tint = 0xf6d8ff; R.TintA = .55f * j * (.7f + .3f * Sin(T * 22)); }
                R.Draw(P, Yaw, Theme, 1, false, Height);
            }
            else if (State == St.Dying || State == St.Gone) { R.Shadow = 0; R.Lift = 11; R.DrawEmpty(Theme); }
            else if (State == St.Egg)
            {
                float q = T / .32f, w = Math.Max(0, Sin(T * (1.6 + T * .12))) * Smooth(T / 9); R.Lift = 14 * Math.Max(0, 1 - q * q); R.Size = Smooth(T / .22f) + .12f * Sin(Math.Min(1, T / .5f) * Math.PI);
                R.Shadow = Math.Min(1, q); R.DrawEgg(Theme, Stage, egx, Sin(T * 27) * 10 * w * w);
            }
            else
            {
                if (State == St.Hatch) { R.Shell = T < 1.3f ? 3 : 0; R.Lift = T < 1.3f ? 7 * Smooth(T / .6f) + .8f * Sin(T * 13) : 7 * (1 - Smooth((T - 1.3f) / .22f)); }
                R.Draw(P, Yaw, Theme, eyes, Anger, State == St.Drag ? 1e6f : Height);
            }
            if (State == St.Dying && T > 1.3f)
            {
                float end = 1 - Smooth((T - 4.7f) / .8f), g = Clamp((T - 1.3f) / 3.2f, 0, 1); float[] an = new float[RayAng.Length]; for (int i = 0; i < an.Length; i++) an[i] = RayAng[i] + T * (i % 2 == 0 ? .5f : -.35f);
                R.Rays(Fx, MidY - 11 * S * Smooth((T - .9f) / 2.8f), an, 1 + (int)(g * 11), 12 + 24 * g, .1f + .07f * g + (T > 4.6f ? .25f * end : 0), (int)(190 * end), 0xd070ff);
            }
            if (bite && Meal != Food.Head)
            {
                int eaten = e < .5f ? 0 : Math.Min(14, 3 + (int)((e - .5f) / .17f)); float px = S * (.55f + .45f * R.Size);
                R.Item(Food.All[Meal], R.MouthX + face * (5 - eaten * .45f) * px, R.MouthY + S - drop * S, px, eaten, face > 0, time);
            }
            foreach (Part p in parts)
            {
                float a = p.Age / p.Life; int al = (int)(255 * Math.Min(1, (1 - a) * 2.2f));
                if (p.Kind == 0) R.Rect(p.X - p.Size / 2, p.Y - p.Size / 2, p.Size, p.Size, al, p.Col);
                else if (p.Kind == 1) R.Sprite(Heart, "krw", new[] { 0x2a0a0e, 0xf02c3a, 0xffd0d0 }, p.X, p.Y, p.Size, al);
                else if (p.Kind == 2) { float z = p.Size * (1 + a * 1.1f); R.Rect(p.X - z / 2, p.Y - z / 2, z, z, al, FireCols[Math.Min(3, (int)(a * 4.4f))]); }
                else if (p.Kind == 3) { float z = p.Size * (.7f + a * .7f); R.Sprite(Zed, "w", new[] { 0x1e2a48 }, p.X + z * .7f, p.Y + z * .7f, z, al); R.Sprite(Zed, "w", new[] { 0xffffff }, p.X, p.Y, z, al); }
                else if (p.Kind == 5) { float q = .5f + .5f * Sin(p.Age * 9 + p.Size * 40); R.Sprite(Orb, "kgyw", new[] { 0x2c6a12, q > .5f ? 0x86dc28 : 0xb6ea30, q > .5f ? 0xd8ff5a : 0xf4ff8a, 0xffffff }, p.X, p.Y, p.Size, al); }
                else { int g = (int)(110 - 60 * a); R.Rect(p.X - p.Size / 2, p.Y - p.Size / 2, p.Size, p.Size, al * 2 / 3, g << 16 | g << 8 | g); }
            }
            if (wz > 0) Giddy(wz);
            if (State == St.Alert && T % .7f < .5f) R.Sprite(Bang, "kr", new[] { 0x30060a, 0xff3a2a }, R.HeadX, R.HeadY - 7 * S, S * 1.2f, 255);
        }
    }
}
