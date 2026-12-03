namespace PhysicsSandbox;

public sealed unsafe class Renderer
{
    public enum Mode { Material, Heat, Oxygen }

    readonly int[] pal = new int[128];
    public Mode View = Mode.Material;

    public Renderer()
    {
        for (int i = 0; i < 128; i++) pal[i] = C(120, 120, 130);
        pal[El.E] = C(14, 16, 22);
        pal[El.WA] = C(60, 140, 235);
        pal[El.ST] = C(190, 200, 215);
        pal[El.ME] = C(190, 196, 206);
        pal[El.RK] = C(120, 112, 96);
        pal[El.ACID] = C(200, 220, 90);
        pal[El.IC] = C(170, 220, 250);
        pal[El.SN] = C(214, 185, 110);
        pal[El.FR] = C(255, 70, 20);
        pal[El.BF] = C(70, 170, 255);
        pal[El.SRC] = C(255, 240, 160);
        pal[El.GL] = C(190, 230, 255);
        pal[El.GH] = C(130, 136, 152);
        pal[El.FG] = C(225, 235, 120);
        pal[El.WD] = C(140, 96, 48);
        pal[El.WW] = C(104, 80, 46);
        pal[El.CH] = C(60, 52, 48);
        pal[El.CC] = C(38, 36, 40);
        pal[El.ML] = C(255, 150, 40);
        pal[El.EO] = C(170, 120, 220);
        pal[El.LI] = C(190, 150, 240);
        pal[El.OIL] = C(90, 70, 30);
        pal[El.WK] = C(226, 208, 170);
        pal[El.GLS] = C(180, 220, 235);
        pal[El.MG] = C(255, 170, 90);
        pal[El.URA] = C(120, 200, 60);
        pal[El.SMK] = C(112, 115, 124);
        pal[El.NIT] = C(165, 225, 255);
        pal[El.NG] = C(120, 160, 200);
        pal[El.DMP] = C(200, 140, 70);
        pal[El.DRN] = C(150, 160, 175);
    }

    static int C(int r, int g, int b) => unchecked((int)0xFF000000 | (r << 16) | (g << 8) | b);

    public void Render(Sim s, int[] buf)
    {
        int w = s.W, h = s.H;
        var mode = View;
        var p = pal;

        Parallel.For(0, h, y =>
        {
            byte* T = s.T, bn = s.bn, X = s.X;
            float* tp = s.tp, ox = s.ox;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int i = row + x;
                int col;
                if (mode == Mode.Heat)
                {
                    float t = Math.Clamp((tp[i] + 200f) / 1500f, 0f, 1f);
                    col = C((int)(255 * t), (int)(90 * (1 - MathF.Abs(t - .5f) * 2)), (int)(255 * (1 - t)));
                }
                else if (mode == Mode.Oxygen)
                {
                    if (!s.Gy(i)) col = C(40, 40, 46);
                    else { int o = (int)Math.Clamp(ox[i] * 2.2f, 0, 255); col = C(255 - o, o, 90); }
                }
                else
                {
                    byte t = T[i];
                    col = p[t];
                    if (t == El.WA && X[i] >= 200) col = C(90, 230, 110);
                    else if ((t == El.OIL || t == El.WK) && bn[i] != 0) col = C(255, 120, 40);
                    else if ((t == El.WD || t == El.WW || t == El.CH || t == El.CC) && bn[i] != 0)
                        col = C(230, 110, 40);
                    else if (t == El.ME && X[i] != 0) col = C(240, 240, 250);
                    else if (t == El.E && tp[i] > 120f)
                    {
                        int k = (int)Math.Clamp((tp[i] - 120f) / 6f, 0, 90);
                        col = C(14 + k, 16 + k / 3, 22);
                    }
                }
                buf[i] = col;
            }
        });
    }
}
