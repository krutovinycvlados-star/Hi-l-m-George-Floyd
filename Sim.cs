using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PhysicsSandbox;

public static class El
{
    public const byte E = 0, WA = 1, ST = 2, ME = 3, RK = 4, ACID = 5, IC = 6, SN = 7,
        FR = 8, BF = 9, SRC = 10, GL = 11, GH = 12, FG = 13, WD = 14, CH = 15, ML = 16,
        EO = 17, CC = 18, LI = 19, WR = 20, TB = 21, FL = 22, PM = 23, TW = 24, BT = 25,
        TS = 26, PN = 29, PP = 30, LN = 31, LP = 32, GEN = 33, PREL = 34, CONV = 37,
        DRN = 38, SMK = 39, WW = 40, DMP = 41, BLW = 42, GLS = 43, MG = 44, OIL = 45,
        WK = 46, URA = 47, WT = 61, NIT = 68, NG = 69;
}

public sealed unsafe class Sim : IDisposable
{
    public readonly int W, H, N;

    public byte* T, X, bn, M, dm, hop, opn, gy;
    public float* tp, t2, ox, ox2, cond, sl;
    int* vis, stk, stk2;
    int visTok;

    Rng rng;
    public byte stamp = 1;
    public float P = 1f;
    public float bp = 100f;
    public float O2 = 1f;
    public float Wind = 0f;
    public float DrLast;
    public readonly Air air;

    static TT* A<TT>(int n) where TT : unmanaged
        => (TT*)NativeMemory.AllocZeroed((nuint)n, (nuint)sizeof(TT));

    public Sim(int w, int h, uint seed = 777)
    {
        W = w; H = h; N = w * h;
        T = A<byte>(N); X = A<byte>(N); bn = A<byte>(N); M = A<byte>(N); dm = A<byte>(N);
        hop = A<byte>(N); opn = A<byte>(N);
        tp = A<float>(N); t2 = A<float>(N); ox = A<float>(N); ox2 = A<float>(N);
        vis = A<int>(N); stk = A<int>(N); stk2 = A<int>(N);
        gy = A<byte>(128); cond = A<float>(128); sl = A<float>(128);

        new Span<float>(tp, N).Fill(20f);
        new Span<float>(ox, N).Fill(100f);

        gy[El.E] = 1; gy[El.ST] = 1; gy[El.GL] = 1; gy[El.GH] = 1; gy[El.FG] = 1;
        gy[El.FR] = 1; gy[El.BF] = 1; gy[El.SMK] = 1; gy[El.NG] = 1;

        new Span<float>(cond, 128).Fill(.06f);
        cond[0] = .1f; cond[1] = .05f; cond[2] = .03f; cond[3] = .45f; cond[6] = .12f;
        cond[8] = .3f; cond[9] = .3f; cond[11] = .03f; cond[12] = .03f; cond[13] = .03f;
        cond[14] = .05f; cond[16] = .3f; cond[20] = .4f; cond[21] = .4f; cond[22] = .006f;
        cond[17] = .3f; cond[19] = .3f; cond[5] = .15f; cond[29] = .4f; cond[30] = .4f;
        cond[31] = .4f; cond[32] = .4f; cond[33] = .4f; cond[39] = .03f; cond[40] = .05f;
        cond[41] = .3f; cond[43] = .12f; cond[44] = .3f; cond[45] = .1f; cond[46] = .05f;
        cond[47] = .3f; cond[El.NIT] = .3f; cond[El.NG] = .1f;

        new Span<float>(sl, 128).Fill(.002f);
        sl[1] = .001f; sl[6] = .004f; sl[7] = .003f; sl[3] = .006f; sl[4] = .0015f;
        sl[14] = .002f; sl[15] = .002f; sl[18] = .002f; sl[40] = .002f; sl[16] = .006f;
        sl[20] = .006f; sl[21] = .005f; sl[22] = .004f; sl[17] = .005f; sl[19] = .005f;
        sl[43] = .003f; sl[44] = .006f; sl[45] = .004f; sl[46] = .002f; sl[47] = .005f;

        rng = new Rng(seed);
        air = new Air(W, H);
    }

    public void Dispose()
    {
        NativeMemory.Free(T); NativeMemory.Free(X); NativeMemory.Free(bn);
        NativeMemory.Free(M); NativeMemory.Free(dm); NativeMemory.Free(hop);
        NativeMemory.Free(opn); NativeMemory.Free(tp); NativeMemory.Free(t2);
        NativeMemory.Free(ox); NativeMemory.Free(ox2); NativeMemory.Free(vis);
        NativeMemory.Free(stk); NativeMemory.Free(stk2); NativeMemory.Free(gy);
        NativeMemory.Free(cond); NativeMemory.Free(sl);
        air.Dispose();
    }

    public void SetPressure(float atm) { P = atm; bp = 100f * MathF.Sqrt(atm); }

    public void Clear()
    {
        new Span<byte>(T, N).Clear(); new Span<byte>(X, N).Clear();
        new Span<byte>(bn, N).Clear(); new Span<byte>(dm, N).Clear();
        new Span<float>(tp, N).Fill(20f); new Span<float>(ox, N).Fill(100f);
        air.Clear();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Gy(int i) => gy[T[i]] != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool Sol(int j) => j >= 0 && j < N && T[j] != 0 && gy[T[j]] == 0 && T[j] != El.WA;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool Fre(int j) => T[j] == El.E || gy[T[j]] != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void Sw(int a, int b)
    {
        byte u = T[a]; T[a] = T[b]; T[b] = u;
        u = X[a]; X[a] = X[b]; X[b] = u;
        u = bn[a]; bn[a] = bn[b]; bn[b] = u;
        float q = tp[a]; tp[a] = tp[b]; tp[b] = q;
        M[a] = M[b] = stamp;
    }

    public void Place(int i, byte t)
    {
        if (t == El.GH || t == El.SMK || t == El.NG) ox[i] = 0;
        T[i] = t;
        X[i] = (byte)((t == El.WD || t == El.WW || t == El.CH || t == El.CC ||
                       t == El.ACID || t == El.EO || t == El.OIL) ? 255 : (t == El.PREL ? 1 : 0));
        bn[i] = 0;
        tp[i] = t == El.NIT ? -196f : t == El.NG ? -150f : t == El.IC ? -30f :
                t == El.ST ? bp + 40f : t == El.SMK ? 120f : t == El.FR ? 520f :
                t == El.BF ? 1300f : (t == El.ML || t == El.MG) ? 1200f : 20f;
    }

    int Noxi(int i)
    {
        int m = -1, x = i % W; float v = 0; int n;
        if (x < W - 1) { n = i + 1; if (gy[T[n]] != 0 && ox[n] > v) { v = ox[n]; m = n; } }
        if (x > 0) { n = i - 1; if (gy[T[n]] != 0 && ox[n] > v) { v = ox[n]; m = n; } }
        if (i + W < N) { n = i + W; if (gy[T[n]] != 0 && ox[n] > v) { v = ox[n]; m = n; } }
        if (i - W >= 0) { n = i - W; if (gy[T[n]] != 0 && ox[n] > v) { v = ox[n]; m = n; } }
        return m;
    }

    bool Ign(int i)
    {
        bool f = tp[i] > 250f;
        if (!f)
        {
            int x = i % W;
            if (x < W - 1 && (T[i + 1] == El.FR || T[i + 1] == El.BF)) f = true;
            else if (x > 0 && (T[i - 1] == El.FR || T[i - 1] == El.BF)) f = true;
            else if (i + W < N && (T[i + W] == El.FR || T[i + W] == El.BF)) f = true;
            else if (i - W >= 0 && (T[i - W] == El.FR || T[i - W] == El.BF)) f = true;
        }
        if (f && ox[i] > 30f)
        {
            T[i] = rng.F() < .5f ? El.BF : El.FR; tp[i] = 900f; ox[i] -= 40f; return true;
        }
        return false;
    }

    void Gas(int i, int x, int y, int dy)
    {
        int ye = y + dy; if (ye < 0 || ye >= H) return;
        if (air.Hold(this, i)) return;
        int v = i + dy * W;
        if (T[v] == El.E && rng.F() < .9f) { Sw(i, v); return; }
        int d = rng.Sign();
        if (x + d >= 0 && x + d < W && T[v + d] == El.E) { Sw(i, v + d); return; }
        for (int s = 1; s <= 14; s++)
            for (int e2 = 0; e2 < 2; e2++)
            {
                int e = e2 == 0 ? d : -d, xx = x + e * s;
                if (xx < 0 || xx >= W) continue;
                int j = y * W + xx;
                if (T[j] == El.E && T[j + dy * W] == El.E && x + e >= 0 && x + e < W && T[i + e] == El.E)
                { Sw(i, i + e); return; }
            }
        if (x + d >= 0 && x + d < W && T[i + d] == El.E && rng.F() < .3f) Sw(i, i + d);
    }

    bool Fall(int i, int x, int y)
    {
        if (y >= H - 1) return false;
        int b = i + W;
        if (gy[T[b]] != 0 || T[b] == El.WA) { Sw(i, b); return true; }
        int d = rng.Sign();
        for (int e2 = 0; e2 < 2; e2++)
        {
            int e = e2 == 0 ? d : -d, xx = x + e;
            if (xx >= 0 && xx < W && (gy[T[b + e]] != 0 || T[b + e] == El.WA)) { Sw(i, b + e); return true; }
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool Sk(byte t, byte u)
    {
        if (gy[u] != 0) return true;
        if (t == El.NIT) return false;
        if (t == El.WA) return u == El.OIL || u == El.NIT;
        return t != El.OIL && (u == El.WA || u == El.OIL || u == El.NIT);
    }

    void MarkHeat()
    {
        new Span<byte>(hop, N).Clear();
        int sp = 0;
        for (int x = 0; x < W; x++)
        {
            if (hop[x] == 0 && gy[T[x]] != 0) { hop[x] = 1; stk[sp++] = x; }
            int j = (H - 1) * W + x;
            if (hop[j] == 0 && gy[T[j]] != 0) { hop[j] = 1; stk[sp++] = j; }
        }
        for (int y = 0; y < H; y++)
        {
            int a = y * W, b = y * W + W - 1;
            if (hop[a] == 0 && gy[T[a]] != 0) { hop[a] = 1; stk[sp++] = a; }
            if (hop[b] == 0 && gy[T[b]] != 0) { hop[b] = 1; stk[sp++] = b; }
        }
        while (sp > 0)
        {
            int i = stk[--sp], x = i % W;
            if (x > 0 && hop[i - 1] == 0 && gy[T[i - 1]] != 0) { hop[i - 1] = 1; stk[sp++] = i - 1; }
            if (x < W - 1 && hop[i + 1] == 0 && gy[T[i + 1]] != 0) { hop[i + 1] = 1; stk[sp++] = i + 1; }
            if (i >= W && hop[i - W] == 0 && gy[T[i - W]] != 0) { hop[i - W] = 1; stk[sp++] = i - W; }
            if (i < N - W && hop[i + W] == 0 && gy[T[i + W]] != 0) { hop[i + W] = 1; stk[sp++] = i + W; }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool Oxc(int j) => gy[T[j]] != 0 && T[j] != El.GH && T[j] != El.SMK && T[j] != El.NG;

    void MarkOpen()
    {
        new Span<byte>(opn, N).Clear();
        int sp = 0;
        for (int x = 0; x < W; x++) if (opn[x] == 0 && Oxc(x)) { opn[x] = 1; stk2[sp++] = x; }
        for (int y = 0; y < H; y++)
        {
            int a = y * W, b = y * W + W - 1;
            if (opn[a] == 0 && Oxc(a)) { opn[a] = 1; stk2[sp++] = a; }
            if (opn[b] == 0 && Oxc(b)) { opn[b] = 1; stk2[sp++] = b; }
        }
        while (sp > 0)
        {
            int i = stk2[--sp], x = i % W;
            if (x > 0 && opn[i - 1] == 0 && Oxc(i - 1)) { opn[i - 1] = 1; stk2[sp++] = i - 1; }
            if (x < W - 1 && opn[i + 1] == 0 && Oxc(i + 1)) { opn[i + 1] = 1; stk2[sp++] = i + 1; }
            if (i >= W && opn[i - W] == 0 && Oxc(i - W)) { opn[i - W] = 1; stk2[sp++] = i - W; }
            if (i < N - W && opn[i + W] == 0 && Oxc(i + W)) { opn[i + W] = 1; stk2[sp++] = i + W; }
        }
    }

    void LevelFluid(byte fluid)
    {
        visTok++;
        int tok = visTok;
        for (int s = 0; s < N; s++)
        {
            if (T[s] != fluid || vis[s] == tok) continue;
            int sp = 0, src = -1, sy = H, snk = -1, ky = -1;
            stk[sp++] = s; vis[s] = tok;
            while (sp > 0)
            {
                int i = stk[--sp], x = i % W, y = i / W;
                if (y > 0 && T[i - W] == El.E)
                {
                    if (y < sy || (y == sy && rng.F() < .3f)) { sy = y; src = i; }
                    if (y - 1 > ky || (y - 1 == ky && rng.F() < .3f)) { ky = y - 1; snk = i - W; }
                }
                if (x > 0 && T[i - 1] == fluid && vis[i - 1] != tok) { vis[i - 1] = tok; stk[sp++] = i - 1; }
                if (x < W - 1 && T[i + 1] == fluid && vis[i + 1] != tok) { vis[i + 1] = tok; stk[sp++] = i + 1; }
                if (y > 0 && T[i - W] == fluid && vis[i - W] != tok) { vis[i - W] = tok; stk[sp++] = i - W; }
                if (y < H - 1 && T[i + W] == fluid && vis[i + W] != tok) { vis[i + W] = tok; stk[sp++] = i + W; }
            }
            if (src >= 0 && snk >= 0 && ky > sy)
            {
                T[snk] = fluid; X[snk] = X[src]; bn[snk] = bn[src]; tp[snk] = tp[src];
                T[src] = El.E; X[src] = 0; bn[src] = 0;
                M[snk] = M[src] = stamp;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static float Dnw(float v) { float a = v - 4f; return a * a; }

    void MixWaterHeat()
    {
        for (int y = 1; y < H; y++)
        {
            bool ltr = rng.F() < .5f;
            for (int k = 0; k < W; k++)
            {
                int x = ltr ? k : W - 1 - k, i = y * W + x;
                if (T[i] != El.WA) continue;
                int j = i - W;
                if (T[j] != El.WA || rng.F() < .3f)
                {
                    int sx = rng.Sign(), xx = x + sx;
                    if (xx >= 0 && xx < W && T[j + sx] == El.WA) j += sx;
                    else if (T[j] != El.WA) continue;
                }
                float df = Dnw(tp[i]) - Dnw(tp[j]);
                if (df > .5f && rng.F() < MathF.Min(.5f, df * .0008f))
                {
                    float q = tp[i]; tp[i] = tp[j]; tp[j] = q;
                    byte w = X[i]; X[i] = X[j]; X[j] = w;
                }
            }
        }
    }

    bool OilBurn(int i, int x)
    {
        int n0 = Noxi(i); float f = n0 >= 0 ? ox[n0] : 0;
        if (bn[i] == 0)
        {
            bool h = tp[i] > 220f;
            if (!h)
                for (int k = 0; k < 4 && !h; k++)
                {
                    int n = k == 0 ? i + 1 : k == 1 ? i - 1 : k == 2 ? i + W : i - W;
                    if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
                    byte u = T[n];
                    if (u == El.FR || u == El.BF || ((u == El.OIL || u == El.WK) && bn[n] != 0)) h = true;
                }
            if (h && f > 25f && rng.F() < .4f) bn[i] = 1;
            return false;
        }
        if (f < 12f) { if (rng.F() < .1f) bn[i] = 0; return false; }
        float kk = MathF.Max(.3f, f / 100f);
        ox[n0] -= 3f;
        tp[i] = MathF.Max(tp[i], 650f);
        if (rng.F() < .15f * kk)
        {
            int pick = rng.Int(3);
            int n = pick == 0 ? i - W : pick == 1 ? i + 1 : i - 1;
            if (n >= 0 && n < N && Math.Abs(n % W - x) <= 1 && T[n] == El.E)
            {
                if (rng.F() < .25f) { Place(n, El.SMK); tp[n] = MathF.Max(tp[i] * .6f, 70f); ox[n] *= .3f; }
                else Place(n, El.FR);
            }
        }
        if (rng.F() < .05f * kk && --X[i] <= 0) { T[i] = El.E; X[i] = 0; bn[i] = 0; return true; }
        return false;
    }

    void Wick(int i, int x)
    {
        int w = X[i];
        if (w < 100 && rng.F() < .06f)
            for (int k = 0; k < 4; k++)
            {
                int n = k == 0 ? i - W : k == 1 ? i + 1 : k == 2 ? i - 1 : i + W;
                if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
                if (T[n] == El.OIL && bn[n] == 0)
                { T[n] = El.E; X[n] = 0; tp[n] = 20f; w = Math.Min(255, w + 155); X[i] = (byte)w; break; }
            }
        if (w > 12)
            for (int k = 0; k < 3; k++)
            {
                int n = k == 0 ? i - W : k == 1 ? i + 1 : i - 1;
                if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
                if (T[n] == El.WK && X[n] + 6 < w && rng.F() < (n == i - W ? .35f : .12f))
                { int a = n == i - W ? 10 : 4; X[n] = (byte)Math.Min(255, X[n] + a); w -= a; X[i] = (byte)w; }
            }
        int n0 = Noxi(i); float f = n0 >= 0 ? ox[n0] : 0;
        if (bn[i] == 0)
        {
            bool h = tp[i] > 300f;
            if (!h)
                for (int k = 0; k < 4 && !h; k++)
                {
                    int n = k == 0 ? i - W : k == 1 ? i + 1 : k == 2 ? i - 1 : i + W;
                    if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
                    byte u = T[n];
                    if (u == El.FR || u == El.BF || ((u == El.OIL || u == El.WK) && bn[n] != 0)) h = true;
                }
            if (h && f > 25f && rng.F() < .3f) bn[i] = 1;
            return;
        }
        if (f < 12f) { if (rng.F() < .1f) bn[i] = 0; return; }
        ox[n0] -= 2f;
        tp[i] = MathF.Max(tp[i], 620f);
        int pick = rng.Int(3);
        int m = pick == 0 ? i - W : pick == 1 ? i + 1 : i - 1;
        if (m >= 0 && m < N && Math.Abs(m % W - x) <= 1 && T[m] == El.E && rng.F() < (w > 0 ? .35f : .15f))
            Place(m, El.FR);
        if (w > 0) { if (rng.F() < .03f) X[i] = (byte)(w - 1); }
        else if (rng.F() < .03f) { T[i] = El.E; X[i] = 0; bn[i] = 0; }
    }

    int SandWet(int i, int x)
    {
        int w = X[i];
        if (tp[i] > 80f)
        {
            if (w > 0 && rng.F() < .2f)
            {
                w = Math.Max(0, w - 12); X[i] = (byte)w;
                for (int k = 0; k < 4; k++)
                {
                    int n = k == 0 ? i - W : k == 1 ? i + 1 : k == 2 ? i - 1 : i + W;
                    if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
                    if (T[n] == El.E) { if (rng.F() < .5f) Place(n, El.ST); break; }
                }
            }
            return w;
        }
        if (w < 255 && rng.F() < .6f)
            for (int k = 0; k < 4; k++)
            {
                int n = k == 0 ? i + 1 : k == 1 ? i - 1 : k == 2 ? i - W : i + W;
                if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
                if (T[n] == El.WA) { T[n] = El.E; X[n] = 0; tp[n] = 20f; w = Math.Min(255, w + 85); X[i] = (byte)w; break; }
            }
        if (w > 40 && rng.F() < .3f)
        {
            int pick = rng.Int(3);
            int n = pick == 0 ? i + W : pick == 1 ? i + 1 : i - 1;
            if (n >= 0 && n < N && Math.Abs(n % W - x) <= 1 && T[n] == El.SN && X[n] + 30 < w)
            { X[n] += 10; w -= 10; X[i] = (byte)w; }
        }
        return w;
    }

    void Radw(int i, int x)
    {
        tp[i] += 1.5f;
        for (int k = 0; k < 4; k++)
        {
            int n = k == 0 ? i + 1 : k == 1 ? i - 1 : k == 2 ? i + W : i - W;
            if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
            if (T[n] == El.WA && X[n] < 200 && rng.F() < .04f) X[n] = 200;
        }
    }

    void Uran(int i, int x)
    {
        int nu = 0, w = 0;
        for (int k = 0; k < 4; k++)
        {
            int n = k == 0 ? i + 1 : k == 1 ? i - 1 : k == 2 ? i + W : i - W;
            if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
            if (T[n] == El.URA) nu++; else if (T[n] == El.WA) w++;
        }
        tp[i] += 5f + 5f * nu * (w > 0 ? 1.6f : 1f) + w * 1.5f;
        if (rng.F() < .03f)
        {
            int pick = rng.Int(4);
            int k2 = pick == 0 ? i + 1 : pick == 1 ? i - 1 : pick == 2 ? i + W : i - W;
            if (k2 >= 0 && k2 < N && Math.Abs(k2 % W - x) <= 1 && Oxc(k2))
                ox[k2] = MathF.Max(0, ox[k2] - 6f);
        }
        if (w > 0)
            for (int k = 0; k < 4; k++)
            {
                int n = k == 0 ? i + 1 : k == 1 ? i - 1 : k == 2 ? i + W : i - W;
                if (n < 0 || n >= N || Math.Abs(n % W - x) > 1 || T[n] != El.WA) continue;
                if (rng.F() < .03f + MathF.Max(0, tp[i] - 80f) / 2500f)
                {
                    float h = MathF.Max(tp[i], tp[n]);
                    Place(n, El.FG); tp[n] = h; tp[i] += 15f;
                    if (rng.F() < .12f) { T[i] = El.RK; X[i] = 0; bn[i] = 0; return; }
                }
            }
        if (tp[i] > 1500f) { T[i] = El.ML; X[i] = 0; bn[i] = 2; }
    }

    void Boom(int i, byte kind)
    {
        bool li = kind == El.LI;
        int rr = li ? 8 : 6, cx = i % W, cy = i / W;
        for (int dy = -rr; dy <= rr; dy++)
            for (int dx = -rr; dx <= rr; dx++)
            {
                if (dx * dx + dy * dy > rr * rr) continue;
                int x = cx + dx, y = cy + dy;
                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                int j = y * W + x;
                if (T[j] == El.RK && rng.F() < .5f) continue;
                float r = rng.F();
                T[j] = li ? (r < .6f ? El.FR : r < .8f ? El.BF : El.E)
                          : (r < .55f ? El.FR : r < .75f ? El.FG : El.E);
                X[j] = 0; bn[j] = 0; tp[j] = li ? 1200f : 900f; ox[j] = 80f;
            }
    }

    void Drain(int i)
    {
        int x = i % W, y = i / W;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int xx = x + dx, yy = y + dy;
                if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                int j = yy * W + xx; byte u = T[j];
                if (u != 0 && (gy[u] != 0 || u == El.WA || u == El.OIL || u == El.ACID ||
                               u == El.EO || u == El.NIT || u == El.ML))
                { T[j] = El.E; X[j] = 0; bn[j] = 0; tp[j] = 20f; }
            }
    }

    void Smoke(int i, int x, int y)
    {
        float h = tp[i];
        if (y == 0) { T[i] = El.E; return; }
        if (air.Hold(this, i)) return;
        if (h < 40f && rng.F() < .004f)
        {
            int k = i; bool o = true;
            while (k >= W) { k -= W; if (T[k] != 0 && gy[T[k]] == 0) { o = false; break; } }
            if (o) { T[i] = El.E; return; }
        }
        bool en = x > 0 && x < W - 1 && Sol(i - 1) && Sol(i + 1);
        float b = MathF.Min(1.2f, MathF.Max(0, (h - 20f) / 180f));
        if (Wind != 0)
        {
            int sg = Wind > 0 ? 1 : -1; float a = MathF.Abs(Wind);
            if (rng.F() < a * .06f && x + sg >= 0 && x + sg < W && T[i + sg] == El.E) { Sw(i, i + sg); return; }
            if (en && a > 1.5f && rng.F() < .03f * (a - 1.5f) && y < H - 1 && T[i + W] == El.E) { Sw(i, i + W); return; }
        }
        if (b < .1f && rng.F() < .1f && y < H - 1 && T[i + W] == El.E) { Sw(i, i + W); return; }
        int s = (rng.F() < .2f + .8f * MathF.Min(1f, b) ? 1 : 0)
              + (en ? (int)MathF.Floor(b * (2f + DrLast * 2f) + rng.F()) : 0);
        int j2 = i, m = 0;
        for (; m < s && j2 >= W && T[j2 - W] == El.E; m++) { Sw(j2, j2 - W); j2 -= W; }
        if (m == 0) Gas(i, x, y, -1);
    }

    void Dr(int i)
    {
        int j = i, e = 0, bd = 0, ws = 0, wn = 0;
        for (int st = 0; st < 90; st++)
        {
            int u = j - W; if (u < 0) break;
            if (Fre(u))
            {
                j = u; int x0 = j % W; int l = 0, r = 0;
                while (l < 7 && x0 - l - 1 >= 0 && !Sol(j - l - 1)) l++;
                while (r < 7 && x0 + r + 1 < W && !Sol(j + r + 1)) r++;
                if (l < 7 && r < 7 && Sol(j - l - 1) && Sol(j + r + 1)) { e++; ws += l + r + 1; wn++; }
            }
            else
            {
                bool f = false;
                for (int d = 1; d <= 10 && !f; d++)
                    for (int sgi = 0; sgi < 2; sgi++)
                    {
                        int sg = sgi == 0 ? -1 : 1, xx = j % W + sg * d;
                        if (xx < 0 || xx >= W) continue;
                        int k = j + sg * d;
                        if (k >= 0 && k < N && Fre(k) && k - W >= 0 && Fre(k - W)) { j = k; bd++; f = true; break; }
                    }
                if (!f) break;
            }
        }
        float dval = MathF.Max(0, e - bd * 4) / 22f
                   * MathF.Min(1f, (wn > 0 ? (float)ws / wn : 9f) / 3f)
                   * MathF.Min(1.5f, MathF.Max(0, (tp[i] - 20f) / 300f));
        dval = MathF.Min(2f, dval);
        ox[i] = MathF.Min(255f, ox[i] + dval * 3f);
        if (dval > DrLast) DrLast = dval;
    }

    public void Step()
    {
        stamp = (byte)(stamp % 250 + 1);
        DrLast *= .9f;

        LevelFluid(El.WA); LevelFluid(El.WA);
        LevelFluid(El.OIL); LevelFluid(El.OIL);
        if (stamp % 4 == 0) { MarkOpen(); MarkHeat(); }

        for (int y = H - 1; y >= 0; y--)
        {
            bool ltr = rng.F() < .5f;
            for (int k = 0; k < W; k++)
            {
                int x = ltr ? k : W - 1 - k, i = y * W + x;
                byte t = T[i];
                if (t == 0 || M[i] == stamp) continue;
                bool dn = y < H - 1;
                int b = i + W;

                if (t == El.WA || t == El.ML || t == El.SN || t == El.ACID || t == El.EO ||
                    t == El.MG || t == El.OIL || t == El.NIT)
                {
                    if (t == El.NIT)
                    {
                        for (int dy = -3; dy <= 3; dy++)
                            for (int dx = -3; dx <= 3; dx++)
                            {
                                int xx = x + dx, yy = y + dy;
                                if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                                int j = yy * W + xx;
                                if (T[j] == El.ST) { Place(j, El.IC); tp[j] = -60f; M[j] = stamp; }
                            }
                        float hh = tp[i] + 196f;
                        if (hh > 1f && rng.F() < MathF.Min(.08f, hh * .0004f))
                        { T[i] = El.NG; X[i] = 0; bn[i] = 0; ox[i] = 0; tp[i] = -150f; continue; }
                        tp[i] = -196f;
                    }
                    if (t == El.OIL && OilBurn(i, x)) continue;
                    if (t == El.MG && tp[i] < 800f) { T[i] = El.GLS; X[i] = 0; continue; }
                    if (t == El.SN)
                    {
                        if (tp[i] > 1100f) { T[i] = El.MG; X[i] = 0; continue; }
                        if (SandWet(i, x) >= 170 && rng.F() < .97f) continue;
                    }
                    if (t == El.ACID && tp[i] > 115f) { T[i] = El.ST; X[i] = 0; tp[i] = bp + 40f; continue; }
                    if (t == El.EO && tp[i] > 130f) { Boom(i, El.LI); continue; }
                    if (t == El.WA)
                    {
                        if (X[i] >= 200) Radw(i, x);
                        if (tp[i] >= bp) { T[i] = El.ST; tp[i] = bp + 40f; continue; }
                        if (tp[i] <= -1f) { T[i] = El.IC; continue; }
                    }
                    if (t == El.ML && tp[i] < 650f)
                    {
                        if (bn[i] == 2) { T[i] = El.URA; bn[i] = 0; } else T[i] = El.ME;
                        X[i] = 0; continue;
                    }
                    if (!dn) continue;
                    if (Sk(t, T[b])) { Sw(i, b); continue; }
                    int d = rng.Sign();
                    if (x + d >= 0 && x + d < W && Sk(t, T[b + d])) { Sw(i, b + d); continue; }
                    if (x - d >= 0 && x - d < W && gy[T[b - d]] != 0) { Sw(i, b - d); continue; }
                    if (t == El.SN) continue;

                    int dp = 0;
                    if (t == El.WA || t == El.OIL)
                        for (int yy = y - 1; yy >= 0 && dp < 24 && T[yy * W + x] == t; yy--) dp++;
                    int spd = t == El.WA ? 1 + (dp >> 1) + (P > 1f ? 1 : 0)
                            : t == El.OIL ? 2 + (dp >> 1) : 2;
                    int far = -1;
                    for (int s = 1; s <= spd; s++)
                    {
                        int nx = x + d * s;
                        if (nx < 0 || nx >= W || T[y * W + nx] != El.E) break;
                        far = y * W + nx;
                    }
                    if (far >= 0) Sw(i, far);
                }
                else if (t == El.ST)
                {
                    if (tp[i] < bp - 6f && rng.F() < .00028f) { T[i] = El.WA; continue; }
                    Gas(i, x, y, -1);
                }
                else if (t == El.GL) Gas(i, x, y, -1);
                else if (t == El.SMK) Smoke(i, x, y);
                else if (t == El.FG) { if (!Ign(i)) Gas(i, x, y, -1); }
                else if (t == El.GH) Gas(i, x, y, -1);
                else if (t == El.NG)
                {
                    if (tp[i] < -20f)
                        for (int k2 = 0; k2 < 4; k2++)
                        {
                            int n = k2 == 0 ? i + 1 : k2 == 1 ? i - 1 : k2 == 2 ? i + W : i - W;
                            if (n < 0 || n >= N || Math.Abs(n % W - x) > 1) continue;
                            if (T[n] == El.ST) { Place(n, El.WA); tp[n] = 3f; M[n] = stamp; }
                        }
                    if (y == 0 || (tp[i] > 0f && rng.F() < .003f)) { T[i] = El.E; X[i] = 0; continue; }
                    Gas(i, x, y, tp[i] < -40f && rng.F() < .5f ? 1 : -1);
                }
                else if (t == El.IC) { if (tp[i] > 2f) { T[i] = El.WA; tp[i] = 1f; } }
                else if (t == El.ME)
                {
                    if (X[i] == 0)
                    {
                        if (tp[i] > 180f && rng.F() < .06f * MathF.Min(1f, (tp[i] - 180f) / 250f))
                        {
                            int pick = rng.Int(4);
                            int n = pick == 0 ? i + 1 : pick == 1 ? i - 1 : pick == 2 ? i + W : i - W;
                            if (n >= 0 && n < N && Math.Abs(n % W - x) <= 1 && T[n] == El.E)
                            { T[n] = El.ME; X[n] = 1; tp[n] = tp[i]; M[n] = stamp; }
                        }
                    }
                    else if (tp[i] < 150f && rng.F() < .15f) { T[i] = El.E; X[i] = 0; }
                }
                else if (t == El.FR || t == El.BF)
                {
                    if (rng.F() < .08f) Dr(i);
                    float f = MathF.Max(.3f, ox[i] / 100f);
                    float bl = air.Blow(this, i);
                    if (ox[i] < 20f || y == 0 ||
                        rng.F() < (t == El.FR ? .06f : .045f) / f + (bl > .7f ? (bl - .7f) * .25f : 0f))
                    {
                        if (rng.F() < .3f) { T[i] = El.GH; X[i] = 9; ox[i] *= .2f; tp[i] = 200f; }
                        else T[i] = El.E;
                        continue;
                    }
                    ox[i] -= 4f;
                    for (int k2 = 0; k2 < 3; k2++)
                    {
                        int ax = x + rng.Int(25) - 12, ay = y + rng.Int(25) - 12;
                        if (ax < 0 || ay < 0 || ax >= W || ay >= H) continue;
                        int nn = ay * W + ax; byte tt = T[nn];
                        if (gy[tt] == 0 || tt == El.GH || tt == El.SMK || tt == El.NG || ox[nn] < 5f) continue;
                        bool ok = true;
                        for (int s2 = 1; s2 < 8; s2++)
                        {
                            int px = x + (int)MathF.Round((ax - x) * s2 / 8f);
                            int py = y + (int)MathF.Round((ay - y) * s2 / 8f);
                            int p2 = py * W + px;
                            if (p2 < 0 || p2 >= N || gy[T[p2]] == 0) { ok = false; break; }
                        }
                        if (ok)
                        {
                            float a = MathF.Min(ox[nn], 10f);
                            ox[nn] -= a; ox[i] = MathF.Min(255f, ox[i] + a * .7f);
                        }
                    }
                    int u = i - W, d = rng.Sign();
                    if (air.Hold(this, i)) { }
                    else if (rng.F() < .6f && u >= 0 && T[u] == El.E) Sw(i, u);
                    else if (x + d >= 0 && x + d < W && u >= 0 && T[u + d] == El.E) Sw(i, u + d);
                    else if (x + d >= 0 && x + d < W && T[i + d] == El.E && rng.F() < .5f) Sw(i, i + d);
                }
                else if (t == El.WD || t == El.WW || t == El.CH || t == El.CC)
                {
                    if (t != El.WD && t != El.WW && Fall(i, x, y)) continue;
                    if (t == El.WW && tp[i] > 110f && rng.F() < .03f)
                    {
                        if (i - W >= 0 && T[i - W] == El.E) Place(i - W, El.ST);
                        if (rng.F() < .12f) { T[i] = El.WD; continue; }
                    }
                    int n0 = Noxi(i); float f = n0 >= 0 ? ox[n0] : 0f;
                    if (bn[i] == 0)
                    {
                        float thr = t == El.WD ? 280f : t == El.WW ? 340f : 350f;
                        if (tp[i] > thr && f > 30f) bn[i] = 1;
                    }
                    else if (f < 15f) { if (rng.F() < .05f) bn[i] = 0; }
                    else
                    {
                        float bw = MathF.Min(1f, air.Blow(this, i) * 1.6f);
                        float kk = MathF.Max(.3f, f / 100f) * (1f + bw * 1.5f);
                        ox[n0] -= 6f;
                        float hot = t == El.WD ? 480f : t == El.WW ? 330f : t == El.CH ? 700f : 850f;
                        tp[i] = MathF.Max(tp[i], hot + bw * 250f);
                        int n = air.Down(this, i);
                        if (n >= 0 && n < N && Math.Abs(n % W - x) <= 1 && T[n] == El.E)
                        {
                            float r = (bw > .05f && rng.F() < bw * .6f) ? .2f : rng.F() / kk;
                            float lim = t == El.WD ? .16f : t == El.WW ? .2f : t == El.CH ? .1f : .06f;
                            if (r < lim)
                            {
                                float sm = t == El.WW ? .7f : t == El.WD ? .35f : 0f;
                                if (rng.F() < sm)
                                { Place(n, El.SMK); tp[n] = MathF.Max(tp[i] * .6f, 70f); ox[n] *= .3f; }
                                else { Place(n, El.GH); X[n] = 9; tp[n] = 300f; ox[n] *= .2f; }
                            }
                            else if (r < .3f) Place(n, El.FR);
                        }
                        float br = (t == El.WD ? .36f : t == El.WW ? .3f : t == El.CH ? .15f : .09f) * kk;
                        if (rng.F() < br && --X[i] <= 0)
                        {
                            if ((t == El.WD || t == El.WW) && rng.F() < .4f) { T[i] = El.CH; X[i] = 120; bn[i] = 0; }
                            else { T[i] = El.E; X[i] = 0; }
                        }
                    }
                }
                else if (t == El.LI) { if (tp[i] > 120f) Boom(i, t); }
                else if (t == El.WK) Wick(i, x);
                else if (t == El.URA) Uran(i, x);
                else if (t == El.DRN) Drain(i);
                else if (t == El.SRC)
                {
                    int pick = rng.Int(4);
                    int n = pick == 0 ? i + 1 : pick == 1 ? i - 1 : pick == 2 ? i + W : i - W;
                    if (n >= 0 && n < N && Math.Abs(n % W - x) <= 1 && T[n] == El.E && rng.F() < .5f)
                    { Place(n, X[i]); M[n] = stamp; }
                }
            }
        }

        HeatPass();
        var q = tp; tp = t2; t2 = q;

        MixWaterHeat();

        OxygenPass();
        var q2 = ox; ox = ox2; ox2 = q2;

        air.Step(this);
    }

    void HeatPass()
    {
        int w = W, h = H;
        Parallel.For(0, h, y =>
        {
            byte* Tl = T, gyl = gy, hopl = hop;
            float* tpl = tp, t2l = t2, condl = cond, sll = sl;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int i = row + x; byte t = Tl[i];
                if (t == El.FR) { t2l[i] = 520f; continue; }
                if (t == El.BF) { t2l[i] = 1300f; continue; }
                float s = (x > 0 ? tpl[i - 1] : 20f) + (x < w - 1 ? tpl[i + 1] : 20f)
                        + (y > 0 ? tpl[i - w] : 20f) + (y < h - 1 ? tpl[i + w] : 20f);
                float v = tpl[i] + condl[t] * (s / 4f - tpl[i]);
                if (gyl[t] != 0)
                {
                    if (hopl[i] != 0) v += (t == El.E ? .012f : .003f) * (20f - v);
                }
                else
                {
                    int c = (x > 0 ? hopl[i - 1] : 1) + (x < w - 1 ? hopl[i + 1] : 1)
                          + (y > 0 ? hopl[i - w] : 1) + (y < h - 1 ? hopl[i + w] : 1);
                    if (c != 0) v += sll[t] * c * (20f - v);
                }
                t2l[i] = v;
            }
        });
    }

    void OxygenPass()
    {
        int w = W, h = H;
        float tg = O2 * 100f;
        Parallel.For(0, h, y =>
        {
            byte* Tl = T, gyl = gy, opnl = opn;
            float* oxl = ox, ox2l = ox2;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int i = row + x; byte t = Tl[i];
                if (gyl[t] == 0 || t == El.GH || t == El.SMK || t == El.NG) { ox2l[i] = 0f; continue; }
                float s = 0; int n = 0; float v; byte u;

                if (x > 0) { u = Tl[i - 1]; v = (gyl[u] != 0 && u != El.GH && u != El.SMK && u != El.NG) ? oxl[i - 1] : -1f; }
                else v = tg;
                if (v >= 0) { s += v; n++; }

                if (x < w - 1) { u = Tl[i + 1]; v = (gyl[u] != 0 && u != El.GH && u != El.SMK && u != El.NG) ? oxl[i + 1] : -1f; }
                else v = tg;
                if (v >= 0) { s += v; n++; }

                if (y > 0) { u = Tl[i - w]; v = (gyl[u] != 0 && u != El.GH && u != El.SMK && u != El.NG) ? oxl[i - w] : -1f; }
                else v = tg;
                if (v >= 0) { s += v; n++; }

                if (y < h - 1) { u = Tl[i + w]; v = (gyl[u] != 0 && u != El.GH && u != El.SMK && u != El.NG) ? oxl[i + w] : -1f; }
                else v = -1f;
                if (v >= 0) { s += v; n++; }

                ox2l[i] = n > 0
                    ? oxl[i] + .8f * (s / n - oxl[i]) + (opnl[i] != 0 ? .003f * (tg - oxl[i]) : 0f)
                    : oxl[i];
            }
        });
    }

    public void Paint(int cx, int cy, int radius, byte t, bool infinite)
    {
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy > radius * radius) continue;
                int x = cx + dx, y = cy + dy;
                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                int i = y * W + x;
                if (t == 99) { T[i] = El.E; X[i] = 0; bn[i] = 0; tp[i] = 20f; continue; }
                if (infinite) { T[i] = El.SRC; X[i] = t; bn[i] = 0; tp[i] = 20f; continue; }
                Place(i, t);
            }
    }

    public void Heat(int cx, int cy, int radius, float delta)
    {
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                int i = y * W + x;
                tp[i] = Math.Clamp(tp[i] + delta, -200f, 2000f);
            }
    }

    void Fill(int x0, int y0, int x1, int y1, byte t)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (x < 1 || y < 1 || x >= W - 1 || y >= H - 1) continue;
                int i = y * W + x; dm[i] = 0;
                if (t == El.E) { T[i] = El.E; X[i] = 0; bn[i] = 0; tp[i] = 20f; ox[i] = 100f; }
                else Place(i, t);
            }
    }

    void Damper(int x0, int y0, int x1, int y1, byte kind, bool closed)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (x < 1 || y < 1 || x >= W - 1 || y >= H - 1) continue;
                int i = y * W + x; dm[i] = kind;
                T[i] = closed ? El.DMP : El.E; X[i] = 0; tp[i] = 20f;
            }
    }

    public string BuildStove(char kind, int cx, int g)
    {
        cx = Math.Clamp(cx, 14, W - 15);
        g = Math.Clamp(g, 20, H - 3);

        Fill(cx - 12, Math.Max(1, g - 52), cx + 12, g, El.E);
        Fill(cx - 12, g + 1, cx + 12, g + 1, El.RK);
        Fill(cx - 5, g - 11, cx + 5, g, El.RK);
        Fill(cx - 3, g - 2, cx + 3, g - 1, El.E);
        Fill(cx - 3, g - 3, cx + 3, g - 3, El.ME);
        Fill(cx - 2, g - 3, cx - 2, g - 3, El.E);
        Fill(cx, g - 3, cx, g - 3, El.E);
        Fill(cx + 2, g - 3, cx + 2, g - 3, El.E);
        Fill(cx - 3, g - 10, cx + 3, g - 4, El.E);
        Fill(cx - 2, g - 6, cx + 2, g - 4, kind == 'd' ? El.WW : El.WD);

        if (kind == 'b')
        {
            Fill(cx, g - 11, cx, g - 11, El.E);
            Fill(cx - 1, g - 15, cx + 6, g - 15, El.RK);
            Fill(cx - 1, g - 14, cx - 1, g - 12, El.RK);
            Fill(cx + 1, g - 13, cx + 1, g - 12, El.RK);
            Fill(cx + 1, g - 13, cx + 6, g - 13, El.RK);
            Fill(cx + 4, g - 18, cx + 4, g - 16, El.RK);
            Fill(cx + 6, g - 18, cx + 6, g - 14, El.RK);
            Fill(cx + 5, g - 15, cx + 5, g - 15, El.E);
            Damper(cx - 5, g - 2, cx - 4, g - 1, 2, false);
        }
        else
        {
            int ch = Math.Min(28, g - 14);
            Fill(cx - 1, g - 11, cx + 1, g - 11, El.E);
            Fill(cx - 2, g - 11 - ch, cx - 2, g - 12, El.RK);
            Fill(cx + 2, g - 11 - ch, cx + 2, g - 12, El.RK);
            Damper(cx - 1, g - 14, cx + 1, g - 14, 1, kind == 'd');
            if (kind == 'g') Damper(cx - 5, g - 2, cx - 4, g - 1, 2, false);
            else { Fill(cx + 4, g - 9, cx + 5, g - 6, El.E); Fill(cx + 8, g - 3, cx + 10, g, El.WD); }
        }
        Place((g - 7) * W + cx, El.FR);

        return kind switch
        {
            'g' => "Хорошая печь: высокий дымоход, шибер и поддувало открыты",
            'b' => "Плохая печь: короткий узкий дымоход с изгибами, дым пойдёт в комнату",
            _ => "Опасная печь: шибер закрыт, топка открыта, дрова сырые"
        };
    }

    public bool ToggleDamper(int cx, int cy)
    {
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                int i = y * W + x;
                if (dm[i] == 0) continue;
                byte k = dm[i];
                bool closing = T[i] != El.DMP;
                for (int j = 0; j < N; j++)
                    if (dm[j] == k)
                    {
                        if (closing) { T[j] = El.DMP; X[j] = 0; }
                        else { T[j] = El.E; X[j] = 0; tp[j] = 20f; ox[j] = 100f; }
                    }
                return true;
            }
        return false;
    }
}
