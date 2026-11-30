using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;

namespace JAHONGIR;

public sealed class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _batch = null!;
    private Texture2D _pixel = null!;
    private readonly List<BaseNode> _bases = new();
    private readonly List<Army> _armies = new();
    private readonly HashSet<BaseNode> _selected = new();
    private readonly Random _random = new(2026);
    private int _level = 1;
    private float _aiTimer;
    private float _campaignBanner = 3f;
    private bool _paused;
    private bool _defeat;
    private bool _transferMode;
    private float _energy = 120f;
    private int _upgradeLevel = 1;
    private float _introTimer;
    private bool _introComplete;
    private Texture2D? _welcomeLineTexture;
    private Texture2D? _titleTexture;
    private Texture2D? _brandTexture;
    private bool _showSettings;
    private readonly Dictionary<string, Texture2D> _hudTextCache = new();
    private const float WorldWidth = 1920f;
    private const float WorldHeight = 1080f;
    private float _cameraZoom = 1f;
    private Vector2 _cameraOffset = new(-320f, -180f);

    private static readonly Color[] Factions =
    {
        new(42, 164, 255), new(244, 76, 88), new(255, 184, 54), new(164, 105, 245)
    };

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.IsFullScreen = true;
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        Content.RootDirectory = "Content";
        IsMouseVisible = false;
        Window.AllowUserResizing = false;
    }

    protected override void Initialize()
    {
        _graphics.ApplyChanges();
        GameLanguage.Load();
        LoadProgress();
        TouchPanel.EnabledGestures = GestureType.FreeDrag;
        CreateLevel(_level);
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _welcomeLineTexture = CreateAndroidTextTexture("Добро пожаловать в игру", 1080, 110, 54);
        _titleTexture = CreateAndroidTextTexture("JAHONGIR", 1000, 190, 146);
        _brandTexture = CreateAndroidTextTexture("ОТ SHOHIN TAJIKISTAN", 900, 100, 48);
    }

    private void CreateLevel(int level)
    {
        _bases.Clear();
        _armies.Clear();
        _selected.Clear();
        _defeat = false;
        _transferMode = false;
        _energy += 35f;
        _campaignBanner = 3f;

        int count = Math.Min(48 + level * 3, 96);
        int enemyCount = Math.Min(1 + level / 3, 3);
        var points = new List<Vector2>();
        // Keep bases separated so every level remains readable on a phone.
        for (int i = 0; i < count; i++)
        {
            Vector2 p = Vector2.Zero;
            for (int attempt = 0; attempt < 90; attempt++)
            {
                p = new Vector2(110 + (float)_random.NextDouble() * 1700,
                               110 + (float)_random.NextDouble() * 860);
                if (points.All(old => Vector2.DistanceSquared(old, p) > 88 * 88)) break;
            }
            points.Add(p);
        }

        int playerCount = Math.Min(5, Math.Max(3, 2 + level / 4));
        for (int i = 0; i < playerCount; i++)
            _bases.Add(new BaseNode(points[i], 0, 34 + level * 2 - i * 4, 1.25f));
        for (int e = 0; e < enemyCount; e++)
        {
            int index = count - 1 - e;
            _bases.Add(new BaseNode(points[index], e + 1, 38 + level * 3, 1.25f + level * .025f));
        }
        for (int i = playerCount; i < count - enemyCount; i++)
            _bases.Add(new BaseNode(points[i], -1, 12 + level / 2, .9f + (float)_random.NextDouble() * .4f));
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            if (_defeat) { _level = 1; CreateLevel(_level); }
            else _paused = !_paused;
        }
        float dt = Math.Min(.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        if (!_introComplete)
        {
            _introTimer += dt;
            if (_introTimer >= 5.2f) _introComplete = true;
            base.Update(gameTime);
            return;
        }
        if (_paused) { base.Update(gameTime); return; }

        _campaignBanner = Math.Max(0, _campaignBanner - dt);

        foreach (var b in _bases.Where(b => b.Owner >= 0))
            b.Troops = Math.Min(999, b.Troops + b.Production * dt);
        _energy += _bases.Count(b => b.Owner == 0) * .42f * dt;

        UpdateArmies(dt);
        UpdateOpponents(dt);
        HandleTouch();

        if (!_bases.Any(b => b.Owner == 0) && !_defeat) _defeat = true;
        if (_bases.All(b => b.Owner == 0))
        {
            _level++;
            CreateLevel(_level);
            SaveProgress();
        }
        base.Update(gameTime);
    }

    private void UpdateArmies(float dt)
    {
        foreach (var army in _armies.ToArray())
        {
            Vector2 delta = army.Target.Position - army.Position;
            float distance = delta.Length();
            float step = 245f * dt;
            if (distance <= step)
            {
                ResolveBattle(army);
                _armies.Remove(army);
            }
            else if (distance > .01f)
                army.Position += delta / distance * step;
        }
    }

    private void ResolveBattle(Army army)
    {
        var target = army.Target;
        if (target.Owner == army.Owner)
        {
            target.Troops = Math.Min(999, target.Troops + army.Count);
            return;
        }

        target.Troops -= army.Count;
        if (target.Troops < 0)
        {
            target.Owner = army.Owner;
            target.Troops = -target.Troops;
        }
        else if (target.Troops == 0)
        {
            target.Owner = army.Owner;
            target.Troops = 1;
        }
    }

    private void UpdateOpponents(float dt)
    {
        _aiTimer += dt;
        if (_aiTimer < Math.Max(1.4f, 4.8f - _level * .10f)) return;
        _aiTimer = 0;

        foreach (int faction in Enumerable.Range(1, 3))
        {
            var sources = _bases.Where(b => b.Owner == faction && b.Troops > 18)
                .OrderByDescending(b => b.Troops).ToList();
            if (sources.Count == 0) continue;
            var source = sources[0];
            var target = _bases.Where(b => b.Owner != faction)
                .OrderBy(b => (b.Owner == -1 ? -12f : 0f) + b.Troops + Vector2.Distance(b.Position, source.Position) * .018f)
                .FirstOrDefault();
            if (target != null) Send(source, target, (int)(source.Troops * .48f));
        }
    }

    private string ProgressPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "jahongir-progress.txt");

    private void LoadProgress()
    {
        try
        {
            if (!File.Exists(ProgressPath)) return;
            string[] values = File.ReadAllLines(ProgressPath);
            if (values.Length > 0 && int.TryParse(values[0], out int savedLevel))
                _level = Math.Clamp(savedLevel, 1, 1000);
            if (values.Length > 1 && float.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float savedEnergy))
                _energy = Math.Clamp(savedEnergy, 0f, 100000f);
            if (values.Length > 2 && int.TryParse(values[2], out int savedUpgrade))
                _upgradeLevel = Math.Clamp(savedUpgrade, 1, 1000);
        }
        catch
        {
            _level = 1;
            _energy = 120f;
            _upgradeLevel = 1;
        }
    }

    private void SaveProgress()
    {
        try
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Directory.CreateDirectory(folder);
            File.WriteAllLines(ProgressPath, new[]
            {
                _level.ToString(CultureInfo.InvariantCulture),
                _energy.ToString("R", CultureInfo.InvariantCulture),
                _upgradeLevel.ToString(CultureInfo.InvariantCulture)
            });
        }
        catch { }
    }

    private void SetCameraZoom(float zoom)
    {
        Vector2 screenCenter = new(640f, 360f);
        Vector2 worldCenter = (screenCenter - _cameraOffset) / _cameraZoom;
        _cameraZoom = Math.Clamp(zoom, .65f, 1.8f);
        _cameraOffset = screenCenter - worldCenter * _cameraZoom;
        ClampCamera();
    }

    private void ClampCamera()
    {
        float minX = 1280f - WorldWidth * _cameraZoom;
        float minY = 720f - WorldHeight * _cameraZoom;
        _cameraOffset.X = minX > 0 ? minX * .5f : Math.Clamp(_cameraOffset.X, minX, 0f);
        _cameraOffset.Y = minY > 0 ? minY * .5f : Math.Clamp(_cameraOffset.Y, minY, 0f);
    }

    private void HandleTouch()
    {
        while (TouchPanel.IsGestureAvailable)
        {
            var gesture = TouchPanel.ReadGesture();
            if (gesture.GestureType == GestureType.FreeDrag)
            {
                _cameraOffset += gesture.Delta;
                ClampCamera();
            }
        }
        var touches = TouchPanel.GetState();
        foreach (var touch in touches)
        {
            if (touch.State != TouchLocationState.Pressed) continue;
            Vector2 p = touch.Position;
            if (_defeat)
            {
                _level = 1;
                _energy = 120f;
                _upgradeLevel = 1;
                CreateLevel(_level);
                SaveProgress();
                continue;
            }
            if (p.Y >= 95 && p.Y <= 145 && p.X >= 1110)
            {
                SetCameraZoom(_cameraZoom + (p.X >= 1180 ? .15f : -.15f));
                continue;
            }
            if (p.Y < 95 && p.X >= 490 && p.X <= 720) { _showSettings = !_showSettings; continue; }
            if (_showSettings)
            {
                if (p.X >= 280 && p.X <= 1000 && p.Y >= 155 && p.Y < 595)
                {
                    int languageIndex = Math.Clamp((int)((p.Y - 165) / 42), 0, GameLanguage.Languages.Length - 1);
                    GameLanguage.Set(GameLanguage.Languages[languageIndex].Code);
                }
                _showSettings = false;
                continue;
            }
            // Bottom-right controls: upgrade economy or transfer troops between owned bases.
            if (p.Y >= 620 && p.X >= 940)
            {
                int cost = 40 * _upgradeLevel;
                if (_energy < cost) { _campaignBanner = 1.2f; continue; }
                _energy -= cost; _upgradeLevel++;
                foreach (var ownedBase in _bases.Where(b => b.Owner == 0)) ownedBase.Production += .22f;
                SaveProgress();
                continue;
            }
            if (p.Y >= 620 && p.X >= 620 && p.X < 940)
            {
                _transferMode = _selected.Count > 0;
                continue;
            }
            Vector2 worldPoint = (p - _cameraOffset) / _cameraZoom;
            var hit = _bases.OrderBy(b => Vector2.DistanceSquared(b.Position, worldPoint))
                .FirstOrDefault(b => Vector2.DistanceSquared(b.Position, worldPoint) < (52 / _cameraZoom) * (52 / _cameraZoom));

            if (hit == null)
            {
                _selected.Clear();
                continue;
            }

            if (hit.Owner == 0 && _transferMode && _selected.Count > 0 && !_selected.Contains(hit))
            {
                foreach (var source in _selected.ToArray())
                    if (source.Owner == 0 && source.Troops >= 2) Send(source, hit, Math.Max(1, (int)(source.Troops * .45f)));
                _selected.Clear(); _transferMode = false;
            }
            else if (hit.Owner == 0)
            {
                if (!_selected.Add(hit)) _selected.Remove(hit);
            }
            else if (_selected.Count > 0)
            {
                // Every selected friendly base launches at the same destination.
                foreach (var source in _selected.ToArray())
                    if (source.Owner == 0 && source.Troops >= 2)
                        Send(source, hit, Math.Max(1, (int)(source.Troops * .68f)));
                _selected.Clear();
            }
        }
    }

    private void Send(BaseNode from, BaseNode to, int amount)
    {
        amount = Math.Clamp(amount, 1, Math.Max(1, (int)from.Troops - 1));
        from.Troops -= amount;
        _armies.Add(new Army(from.Position, to, from.Owner, amount));
    }

    protected override void Draw(GameTime gameTime)
    {
        if (!_introComplete)
        {
            DrawWelcomeScreen();
            base.Draw(gameTime);
            return;
        }

        GraphicsDevice.Clear(new Color(8, 17, 29));
        _batch.Begin(samplerState: SamplerState.LinearClamp,
            transformMatrix: Matrix.CreateScale(_cameraZoom) * Matrix.CreateTranslation(_cameraOffset.X, _cameraOffset.Y, 0));

        // Large tactical field: clean background, fine grid and connected base routes.
        for (int x = 0; x < (int)WorldWidth; x += 40)
            DrawRect(new Rectangle(x, 0, 1, (int)WorldHeight), new Color(24, 42, 58, 120));
        for (int y = 0; y < (int)WorldHeight; y += 40)
            DrawRect(new Rectangle(0, y, (int)WorldWidth, 1), new Color(24, 42, 58, 120));

        for (int i = 0; i < _bases.Count; i++)
        {
            var a = _bases[i];
            var nearest = _bases.Where(b => b != a)
                .OrderBy(b => Vector2.DistanceSquared(a.Position, b.Position)).Take(2);
            foreach (var b in nearest)
                DrawLine(a.Position, b.Position, new Color(48, 73, 91, 75), 2);
        }

        foreach (var army in _armies)
        {
            Color c = Factions[Math.Clamp(army.Owner, 0, Factions.Length - 1)];
            DrawCircle(army.Position, 11, new Color(255, 255, 255, 35));
            DrawCircle(army.Position, 7, c);
            DrawNumber(army.Position + new Vector2(10, -15), army.Count, Color.White, .8f);
        }

        foreach (var b in _bases)
        {
            Color faction = b.Owner < 0 ? new Color(112, 128, 145) : Factions[Math.Clamp(b.Owner, 0, 3)];
            DrawCircle(b.Position + new Vector2(0, 5), 38, new Color(0, 0, 0, 110));
            DrawCircle(b.Position, 34, new Color((byte)(faction.R * .45f), (byte)(faction.G * .45f), (byte)(faction.B * .45f)));
            DrawCircle(b.Position, 28, faction);
            DrawCircle(b.Position, 21, new Color(13, 26, 42));
            if (_selected.Contains(b))
            {
                DrawRing(b.Position, 43, Color.White, 3);
                DrawRing(b.Position, 48, new Color(75, 190, 255), 2);
            }
            DrawNumber(b.Position + new Vector2(-12, -7), (int)b.Troops, Color.White, 1.15f);
            DrawRect(new Rectangle((int)b.Position.X - 20, (int)b.Position.Y + 43, 40, 5), new Color(31, 46, 62));
            DrawRect(new Rectangle((int)b.Position.X - 20, (int)b.Position.Y + 43,
                (int)(40 * Math.Clamp(b.Troops / 120f, .04f, 1f)), 5), Color.White);
        }

        _batch.End();
        _batch.Begin(samplerState: SamplerState.LinearClamp);

        // Fixed HUD stays sharp and readable while the battlefield zooms and pans.
        // Top status panels and bottom control hint.
        DrawPanel(new Rectangle(22, 18, 250, 66));
        DrawNumber(new Vector2(42, 34), _level, Color.White, 2f);
        DrawTextBars(new Vector2(82, 35), GameLanguage.Get("level"), new Color(160, 185, 205), 1f);
        DrawPanel(new Rectangle(490, 18, 220, 66));
        DrawTextBars(new Vector2(525, 40), GameLanguage.Get("settings"), Color.White, .95f);
        DrawPanel(new Rectangle(735, 18, 235, 66));
        DrawNumber(new Vector2(755, 34), (int)_energy, new Color(255, 204, 93), 1.7f);
        DrawTextBars(new Vector2(815, 35), GameLanguage.Get("gold"), new Color(160, 185, 205), 1f);
        DrawPanel(new Rectangle(1005, 18, 250, 66));
        int owned = _bases.Count(b => b.Owner == 0);
        DrawPanel(new Rectangle(1110, 100, 145, 42));
        DrawTextBars(new Vector2(1123, 110), "ZOOM  -   +", Color.White, .72f);
        DrawNumber(new Vector2(1025, 34), owned, Factions[0], 1.8f);
        DrawTextBars(new Vector2(1070, 35), GameLanguage.Get("bases"), new Color(160, 185, 205), 1f);
        DrawPanel(new Rectangle(22, 635, 560, 58));
        DrawTextBars(new Vector2(42, 655), GameLanguage.Get("attack_hint"), Color.White, .8f);
        DrawPanel(new Rectangle(620, 635, 300, 58));
        DrawTextBars(new Vector2(650, 655), GameLanguage.Get("transfer"), _transferMode ? new Color(255, 211, 100) : Color.White, 1f);
        DrawPanel(new Rectangle(940, 635, 315, 58));
        DrawTextBars(new Vector2(970, 655), GameLanguage.Get("upgrade_cost"), Color.White, .9f);
        DrawNumber(new Vector2(1150, 652), 40 * _upgradeLevel, new Color(255, 204, 93), .9f);

        if (_showSettings) DrawSettingsPanel();

        if (_campaignBanner > 0)
        {
            DrawPanel(new Rectangle(490, 18, 300, 56));
            DrawTextBars(new Vector2(520, 38), GameLanguage.Get("campaign") + "  " + _level.ToString(), Color.White, 1.1f);
        }
        if (_defeat)
        {
            DrawPanel(new Rectangle(390, 290, 500, 120));
            DrawTextBars(new Vector2(535, 320), GameLanguage.Get("defeat"), new Color(255, 110, 110), 2f);
            DrawTextBars(new Vector2(440, 370), GameLanguage.Get("restart"), Color.White, 1f);
        }
        _batch.End();
        base.Draw(gameTime);
    }

    private Texture2D CreateAndroidTextTexture(string text, int width, int height, float textSize)
    {
        using var bitmap = Android.Graphics.Bitmap.CreateBitmap(width, height, Android.Graphics.Bitmap.Config.Argb8888);
        using (var canvas = new Android.Graphics.Canvas(bitmap))
        using (var paint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias))
        {
            paint.Color = Android.Graphics.Color.White;
            paint.TextSize = textSize;
            paint.TextAlign = Android.Graphics.Paint.Align.Center;
            paint.SetTypeface(Android.Graphics.Typeface.Create("sans-serif", Android.Graphics.TypefaceStyle.Bold));
            canvas.DrawText(text, width / 2f, height * .72f, paint);
        }

        var argb = new int[width * height];
        bitmap.GetPixels(argb, 0, width, 0, 0, width, height);
        var pixels = new Color[argb.Length];
        for (int i = 0; i < argb.Length; i++)
        {
            int value = argb[i];
            pixels[i] = new Color((byte)((value >> 16) & 255), (byte)((value >> 8) & 255),
                (byte)(value & 255), (byte)((uint)value >> 24));
        }
        var texture = new Texture2D(GraphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
    }

    private void DrawWelcomeScreen()
    {
        GraphicsDevice.Clear(new Color(5, 12, 24));
        _batch.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.LinearClamp);

        // Animated tactical starfield and a glowing network of territories.
        for (int x = 0; x < 1280; x += 48)
            DrawRect(new Rectangle(x, 0, 1, 720), new Color(30, 62, 82, 55));
        for (int y = 0; y < 720; y += 48)
            DrawRect(new Rectangle(0, y, 1280, 1), new Color(30, 62, 82, 55));

        for (int i = 0; i < 18; i++)
        {
            float phase = _introTimer * (.35f + i * .012f) + i * 1.71f;
            float x = 90 + (i * 173) % 1100 + (float)Math.Sin(phase) * 22;
            float y = 100 + (i * 97) % 520 + (float)Math.Cos(phase * .8f) * 18;
            int radius = 2 + (i % 3);
            DrawCircle(new Vector2(x, y), radius + 7, new Color(42, 155, 220, 18));
            DrawCircle(new Vector2(x, y), radius, new Color(100, 205, 255, 180));
        }

        for (int i = 0; i < 7; i++)
        {
            float x = 140 + i * 165 + (float)Math.Sin(_introTimer * .7f + i) * 20;
            float y = 520 + (float)Math.Cos(_introTimer * .9f + i * .8f) * 38;
            DrawLine(new Vector2(x, y), new Vector2(640, 350), new Color(38, 116, 166, 45), 2);
        }

        float welcomeAlpha = Math.Clamp((_introTimer - .25f) / .8f, 0f, 1f);
        float titleAlpha = Math.Clamp((_introTimer - .9f) / .9f, 0f, 1f);
        float brandAlpha = Math.Clamp((_introTimer - 1.8f) / .8f, 0f, 1f);
        float pulse = 1f + (float)Math.Sin(_introTimer * 2.4f) * .018f;

        DrawCircle(new Vector2(640, 340), 180 + (int)(Math.Sin(_introTimer * 1.8f) * 12), new Color(20, 100, 155, 22));
        DrawRing(new Vector2(640, 340), 178 + (int)(Math.Sin(_introTimer * 1.8f) * 12), new Color(55, 170, 225, 100), 3);

        if (_welcomeLineTexture != null)
            _batch.Draw(_welcomeLineTexture, new Rectangle(100, 160, 1080, 110),
                new Color((byte)218, (byte)235, (byte)248, (byte)(255 * welcomeAlpha)));
        if (_titleTexture != null)
        {
            int w = (int)(1000 * pulse);
            int h = (int)(190 * pulse);
            _batch.Draw(_titleTexture, new Rectangle(640 - w / 2, 285 - h / 2, w, h),
                new Color((byte)255, (byte)210, (byte)112, (byte)(255 * titleAlpha)));
        }
        if (_brandTexture != null)
            _batch.Draw(_brandTexture, new Rectangle(190, 465, 900, 100),
                new Color((byte)195, (byte)220, (byte)238, (byte)(255 * brandAlpha)));

        float barWidth = 360 * Math.Clamp(_introTimer / 5.2f, 0f, 1f);
        DrawRect(new Rectangle(460, 610, 360, 4), new Color(42, 68, 88));
        DrawRect(new Rectangle(460, 610, (int)barWidth, 4), new Color(80, 190, 245));
        _batch.End();
    }

    private void DrawPanel(Rectangle r)
    {
        DrawRect(r, new Color(17, 34, 51, 235));
        DrawRect(new Rectangle(r.X, r.Y, r.Width, 2), new Color(62, 105, 137));
        DrawRect(new Rectangle(r.X, r.Bottom - 2, r.Width, 2), new Color(8, 19, 31));
    }

    private void DrawLine(Vector2 a, Vector2 b, Color color, int thickness)
    {
        Vector2 d = b - a;
        float length = d.Length();
        if (length < 1) return;
        float angle = (float)Math.Atan2(d.Y, d.X);
        _batch.Draw(_pixel, a, null, color, angle, Vector2.Zero, new Vector2(length, thickness), SpriteEffects.None, 0);
    }

    private void DrawRect(Rectangle rect, Color color) => _batch.Draw(_pixel, rect, color);

    private void DrawCircle(Vector2 center, int radius, Color color)
    {
        for (int y = -radius; y <= radius; y += 2)
        {
            int half = (int)Math.Sqrt(radius * radius - y * y);
            DrawRect(new Rectangle((int)center.X - half, (int)center.Y + y, Math.Max(1, half * 2), 2), color);
        }
    }

    private void DrawRing(Vector2 center, int radius, Color color, int thickness)
    {
        for (int angle = 0; angle < 360; angle += 4)
        {
            double a = Math.PI * angle / 180;
            DrawRect(new Rectangle((int)(center.X + Math.Cos(a) * radius),
                (int)(center.Y + Math.Sin(a) * radius), thickness, thickness), color);
        }
    }

    // Compact built-in 3x5 bitmap digits/letters; no external font assets required.
    private static readonly string[] Glyphs =
    {
        "111101101101111","010110010010111","111001111100111","111001111001111",
        "101101111001001","111100111001111","111100111101111","111001001001001",
        "111101111101111","111101111001111"
    };

    private void DrawNumber(Vector2 p, int value, Color color, float scale)
    {
        string s = Math.Max(0, value).ToString();
        float x = p.X;
        foreach (char ch in s)
        {
            string bits = Glyphs[ch - '0'];
            for (int i = 0; i < 15; i++)
                if (bits[i] == '1')
                    DrawRect(new Rectangle((int)(x + (i % 3) * 3 * scale),
                        (int)(p.Y + (i / 3) * 3 * scale), Math.Max(1, (int)(2.5f * scale)),
                        Math.Max(1, (int)(2.5f * scale))), color);
            x += 12 * scale;
        }
    }

    private Texture2D CreateHudTextTexture(string text)
    {
        int width = Math.Clamp(text.Length * 30 + 24, 80, 1100);
        const int height = 54;
        using var bitmap = Android.Graphics.Bitmap.CreateBitmap(width, height, Android.Graphics.Bitmap.Config.Argb8888);
        using (var canvas = new Android.Graphics.Canvas(bitmap))
        using (var paint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias))
        {
            paint.Color = Android.Graphics.Color.White;
            paint.TextSize = 34;
            paint.TextAlign = Android.Graphics.Paint.Align.Left;
            paint.SetTypeface(Android.Graphics.Typeface.Create("sans-serif", Android.Graphics.TypefaceStyle.Bold));
            canvas.DrawText(text, 4, 40, paint);
        }
        var argb = new int[width * height];
        bitmap.GetPixels(argb, 0, width, 0, 0, width, height);
        var pixels = new Color[argb.Length];
        for (int i = 0; i < argb.Length; i++)
        {
            int value = argb[i];
            pixels[i] = new Color((byte)((value >> 16) & 255), (byte)((value >> 8) & 255),
                (byte)(value & 255), (byte)((uint)value >> 24));
        }
        var texture = new Texture2D(GraphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
    }

    private void DrawTextBars(Vector2 p, string text, Color color, float scale)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        if (!_hudTextCache.TryGetValue(text, out var texture))
        {
            texture = CreateHudTextTexture(text);
            _hudTextCache[text] = texture;
        }
        _batch.Draw(texture, p, null, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private void DrawSettingsPanel()
    {
        DrawPanel(new Rectangle(280, 125, 720, 480));
        DrawTextBars(new Vector2(330, 145), GameLanguage.Get("language"), Color.White, 1.15f);
        for (int i = 0; i < GameLanguage.Languages.Length; i++)
        {
            var language = GameLanguage.Languages[i];
            bool active = language.Code == GameLanguage.Current;
            DrawPanel(new Rectangle(320, 190 + i * 42, 640, 38));
            DrawTextBars(new Vector2(345, 193 + i * 42),
                (active ? "✓  " : "") + language.NativeName, active ? new Color(255, 211, 100) : Color.White, .9f);
        }
    }

    public void PauseGame() => _paused = true;
    public void ResumeGame() => _paused = false;

    private sealed class BaseNode
    {
        public Vector2 Position { get; }
        public int Owner { get; set; }
        public float Troops { get; set; }
        public float Production { get; set; }
        public BaseNode(Vector2 position, int owner, float troops, float production)
        { Position = position; Owner = owner; Troops = troops; Production = production; }
    }

    private sealed class Army
    {
        public Vector2 Position { get; set; }
        public BaseNode Target { get; }
        public int Owner { get; }
        public int Count { get; }
        public Army(Vector2 position, BaseNode target, int owner, int count)
        { Position = position; Target = target; Owner = owner; Count = count; }
    }
}
