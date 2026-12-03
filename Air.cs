using System.Runtime.InteropServices;

namespace PhysicsSandbox;

// Поле воздуха на грубой сетке 1/4: давление и вертикальная скорость.
// Эффект тот же, что в оригинале, но считается в 16 раз меньше ячеек.
public sealed unsafe class Air : IDisposable
{
    public const int S = 4;
    readonly int gw, gh, gn, W, H;
    float* pr, vy, pr2;

    public Air(int w, int h)
    {
        W = w; H = h;
        gw = (w + S - 1) / S; gh = (h + S - 1) / S; gn = gw * gh;
        pr = (float*)NativeMemory.AllocZeroed((nuint)gn, sizeof(float));
        pr2 = (float*)NativeMemory.AllocZeroed((nuint)gn, sizeof(float));
        vy = (float*)NativeMemory.AllocZeroed((nuint)gn, sizeof(float));
    }

    public void Dispose() { NativeMemory.Free(pr); NativeMemory.Free(pr2); NativeMemory.Free(vy); }

    public void Clear()
    {
        new Span<float>(pr, gn).Clear();
        new Span<float>(pr2, gn).Clear();
        new Span<float>(vy, gn).Clear();
    }

    int Cell(int i) { int x = i % W / S, y = i / W / S; return y * gw + x; }

    public bool Hold(Sim s, int i) => vy[Cell(i)] > .55f;

    public float Blow(Sim s, int i) { float v = -vy[Cell(i)]; return v > 0 ? v : 0f; }

    public int Down(Sim s, int i)
    {
        float v = vy[Cell(i)];
        if (v < -.3f) return i - s.W;
        if (v > .3f) return i + s.W;
        return i + (((i >> 3) & 1) == 0 ? 1 : -1);
    }

    public void Step(Sim s)
    {
        float* tp = s.tp;
        for (int gy2 = 0; gy2 < gh; gy2++)
            for (int gx = 0; gx < gw; gx++)
            {
                int c = gy2 * gw + gx;
                float hot = 0; int cnt = 0, blocked = 0;
                for (int dy = 0; dy < S; dy++)
                    for (int dx = 0; dx < S; dx++)
                    {
                        int x = gx * S + dx, y = gy2 * S + dy;
                        if (x >= W || y >= H) continue;
                        int i = y * W + x;
                        if (s.Gy(i)) { hot += tp[i]; cnt++; } else blocked++;
                    }
                if (cnt == 0) { vy[c] = 0; pr[c] = 0; continue; }
                float avg = hot / cnt;
                float lift = (avg - 20f) * .0015f;
                float wall = blocked / (float)(S * S);
                vy[c] = vy[c] * .86f - lift * (1f - wall * .6f);
                pr[c] += MathF.Abs(lift) * .2f;
            }

        for (int y = 0; y < gh; y++)
            for (int x = 0; x < gw; x++)
            {
                int c = y * gw + x;
                float sum = pr[c] * 2f; int n = 2;
                if (x > 0) { sum += pr[c - 1]; n++; }
                if (x < gw - 1) { sum += pr[c + 1]; n++; }
                if (y > 0) { sum += pr[c - gw]; n++; }
                if (y < gh - 1) { sum += pr[c + gw]; n++; }
                pr2[c] = sum / n * .97f;
            }
        var q = pr; pr = pr2; pr2 = q;
    }
}
