using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace PhysicsSandbox;

[Activity(Label = "Песочница физики", MainLauncher = true,
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden,
    Theme = "@android:style/Theme.NoTitleBar.Fullscreen")]
public class MainActivity : Activity
{
    GameView game;
    TextView hud;

    static readonly (string Label, byte Id)[] Palette =
    {
        ("Вода", El.WA), ("Металл", El.ME), ("Камень", El.RK), ("Дерево", El.WD),
        ("Сырые дрова", El.WW), ("Уголь", El.CH), ("Кам. уголь", El.CC), ("Песок", El.SN),
        ("Лёд", El.IC), ("Пар", El.ST), ("Лёг. газ", El.GL), ("CO2", El.GH),
        ("Гор. газ", El.FG), ("Огонь", El.FR), ("Гол. огонь", El.BF), ("Масло", El.OIL),
        ("Фитиль", El.WK), ("Стекло", El.GLS), ("Расп. стекло", El.MG), ("Расплав", El.ML),
        ("Уран", El.URA), ("Жидкий азот", El.NIT), ("Кислота", El.ACID), ("Дым", El.SMK),
        ("Слив", El.DRN), ("Ластик", 99)
    };

    protected override void OnCreate(Bundle b)
    {
        base.OnCreate(b);
        Window.AddFlags(WindowManagerFlags.KeepScreenOn);

        var root = new LinearLayout(this) { Orientation = Orientation.Vertical };

        game = new GameView(this);
        game.OnStatus = s => RunOnUiThread(() => hud.Text = s);

        var frame = new FrameLayout(this)
        {
            LayoutParameters = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        frame.AddView(game, new FrameLayout.LayoutParams(
            ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));

        hud = new TextView(this) { Text = "запуск...", TextSize = 12 };
        hud.SetTextColor(Android.Graphics.Color.White);
        hud.SetPadding(14, 14, 14, 14);
        frame.AddView(hud);
        root.AddView(frame);

        root.AddView(BuildToolRow());
        root.AddView(BuildPaletteRow());
        root.AddView(BuildSlidersRow());

        SetContentView(root);
    }

    View BuildToolRow()
    {
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };

        row.AddView(Btn("Пауза", v =>
        {
            game.Paused = !game.Paused;
            ((Button)v).Text = game.Paused ? "Пуск" : "Пауза";
        }));
        row.AddView(Btn("Очистить", _ => game.Simulation?.Clear()));
        row.AddView(Btn("Рисовать", _ => game.Kind = GameView.InputKind.Paint));
        row.AddView(Btn("Нагрев", _ => game.Kind = GameView.InputKind.Heat));
        row.AddView(Btn("Холод", _ => game.Kind = GameView.InputKind.Cool));
        row.AddView(Btn("Шибер", _ => game.Kind = GameView.InputKind.Damper));
        row.AddView(Btn("Беск.", v =>
        {
            game.Infinite = !game.Infinite;
            ((Button)v).Text = game.Infinite ? "Беск. ВКЛ" : "Беск.";
        }));
        row.AddView(Btn("Вид", _ =>
        {
            game.Rnd.View = game.Rnd.View switch
            {
                Renderer.Mode.Material => Renderer.Mode.Heat,
                Renderer.Mode.Heat => Renderer.Mode.Oxygen,
                _ => Renderer.Mode.Material
            };
        }));
        row.AddView(Btn("Печь +", _ => Stove('g')));
        row.AddView(Btn("Печь -", _ => Stove('b')));
        row.AddView(Btn("Печь !", _ => Stove('d')));

        var scroll = new HorizontalScrollView(this);
        scroll.AddView(row);
        return scroll;
    }

    void Stove(char kind)
    {
        var s = game.Simulation;
        if (s == null) return;
        Show(s.BuildStove(kind, s.W / 2, s.H - 6));
    }

    View BuildPaletteRow()
    {
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        foreach (var item in Palette)
        {
            byte id = item.Id;
            row.AddView(Btn(item.Label, _ => { game.Tool = id; game.Kind = GameView.InputKind.Paint; }));
        }
        var scroll = new HorizontalScrollView(this);
        scroll.AddView(row);
        return scroll;
    }

    View BuildSlidersRow()
    {
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };

        row.AddView(Label("Кисть"));
        row.AddView(Slider(1, 16, 3, v=> game.Brush = Math.Max(1, v)));

        row.AddView(Label("Скор."));
        row.AddView(Slider(1, 30, 10, v => game.Speed = v / 10f));

        row.AddView(Label("Давл."));
        row.AddView(Slider(2, 300, 100, v => game.Simulation?.SetPressure(v / 100f)));

        row.AddView(Label("O2"));
        row.AddView(Slider(0, 200, 100, v => { if (game.Simulation != null) game.Simulation.O2 = v / 100f; }));

        row.AddView(Label("Ветер"));
        row.AddView(Slider(-30, 30, 0, v => { if (game.Simulation != null) game.Simulation.Wind = v / 10f; }));

        var scroll = new HorizontalScrollView(this);
        scroll.AddView(row);
        return scroll;
    }

    Button Btn(string text, Action<View> click)
    {
        var b = new Button(this) { Text = text, TextSize = 12 };
        b.SetPadding(16, 4, 16, 4);
        b.Click += (s, e) => click((View)s);
        return b;
    }

    TextView Label(string t)
    {
        var l = new TextView(this) { Text = t, TextSize = 11 };
        l.SetPadding(10, 0, 4, 0);
        return l;
    }

    SeekBar Slider(int min, int max, int val, Action<int> changed)
    {
        var s = new SeekBar(this)
        {
            Max = max - min,
            Progress = val - min,
            LayoutParameters = new LinearLayout.LayoutParams(220, ViewGroup.LayoutParams.WrapContent)
        };
        s.ProgressChanged += (_, e) => { if (e.FromUser) changed(e.Progress + min); };
        return s;
    }

    void Show(string msg) =>
        Android.Widget.Toast.MakeText(this, msg, ToastLength.Long)?.Show();

    protected override void OnDestroy()
    {
        base.OnDestroy();
        game?.Simulation?.Dispose();
    }
}
