using Android.Content;
using Android.Graphics;
using Android.Views;
using System.Collections.Concurrent;

namespace PhysicsSandbox;

public sealed class GameView : SurfaceView, ISurfaceHolderCallback, View.IOnTouchListener
{
    public enum InputKind { Paint, Heat, Cool, Damper }

    readonly record struct Touch(InputKind Kind, int X, int Y);

    Sim sim;
    readonly Renderer renderer;
    Bitmap bmp;
    int[] buf;
    Thread loop;
    volatile bool running;
    readonly ConcurrentQueue<Touch> queue = new();
    readonly Paint paint = new() { FilterBitmap = false, AntiAlias = false, Dither = false };

    public byte Tool = El.WA;
    public int Brush = 3;
    public bool Infinite;
    public bool Paused;
    public float Speed = 1f;
    public InputKind Kind = InputKind.Paint;
    public Action<string> OnStatus;

    public Sim Simulation => sim;
    public Renderer Rnd => renderer;

    public GameView(Context ctx) : base(ctx)
    {
        Holder.AddCallback(this);
        SetOnTouchListener(this);
        renderer = new Renderer();
    }

    public void SurfaceCreated(ISurfaceHolder holder)
    {
        if (sim == null)
        {
            int area = 24000;
            float a = Math.Clamp((float)Width / Math.Max(1, Height), .4f, 2.5f);
            int h = (int)MathF.Round(MathF.Sqrt(area / a));
            int w = (int)MathF.Round(h * a);
            if (w < 32) w = 32;
            if (h < 32) h = 32;
            sim = new Sim(w, h);
            buf = new int[w * h];
            bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
        }
        running = true;
        loop = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        loop.Start();
    }

    public void SurfaceChanged(ISurfaceHolder holder, Format format, int w, int h) { }

    public void SurfaceDestroyed(ISurfaceHolder holder)
    {
        running = false;
        loop?.Join(600);
    }

    public bool OnTouch(View v, MotionEvent e)
    {
        if (sim == null) return true;
        if (e.Action == MotionEventActions.Down || e.Action == MotionEventActions.Move)
        {
            float sx = (float)sim.W / Math.Max(1, Width), sy = (float)sim.H / Math.Max(1, Height);
            for (int p = 0; p < e.PointerCount; p++)
            {
                int gx = (int)(e.GetX(p) * sx), gy = (int)(e.GetY(p) * sy);
                if (gx < 0 || gy < 0 || gx >= sim.W || gy >= sim.H) continue;
                queue.Enqueue(new Touch(Kind, gx, gy));
            }
        }
        return true;
    }

    void Loop()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long nextInfo = 0; int frames = 0; double accum = 0; long last = sw.ElapsedMilliseconds;
        var src = new Rect(0, 0, sim.W, sim.H);

        while (running)
        {
            long now = sw.ElapsedMilliseconds;
            double dt = (now - last) / 1000.0; last = now;
            if (dt > .25) dt = .25;

            while (queue.TryDequeue(out var t))
            {
                switch (t.Kind)
                {
                    case InputKind.Paint: sim.Paint(t.X, t.Y, Brush, Tool, Infinite); break;
                    case InputKind.Heat: sim.Heat(t.X, t.Y, Brush, 60f); break;
                    case InputKind.Cool: sim.Heat(t.X, t.Y, Brush, -60f); break;
                    case InputKind.Damper: sim.ToggleDamper(t.X, t.Y); break;
                }
            }

            if (!Paused)
            {
                accum += dt * 60.0 * Speed;
                int steps = Math.Min(4, (int)accum);
                accum -= steps;
                for (int i = 0; i < steps; i++) sim.Step();
            }

            renderer.Render(sim, buf);
            bmp.SetPixels(buf, 0, sim.W, 0, 0, sim.W, sim.H);

            var holder = Holder;
            var canvas = holder?.LockCanvas();
            if (canvas != null)
            {
                canvas.DrawBitmap(bmp, src, new Rect(0, 0, Width, Height), paint);
                holder.UnlockCanvasAndPost(canvas);
            }

            frames++;
            if (now > nextInfo)
            {
                nextInfo = now + 1000;
                var msg = frames + " FPS · " + sim.W + "x" + sim.H;
                frames = 0;
                OnStatus?.Invoke(msg);
            }
        }
    }
}
