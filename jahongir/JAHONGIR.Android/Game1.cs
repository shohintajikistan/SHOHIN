using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Linq;

namespace JAHONGIR;

public sealed class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _batch = null!;
    private Texture2D _pixel = null!;
    private readonly List<BaseNode> _bases = new();
    private readonly List<Army> _armies = new();
    private readonly Random _random = new(17);
    private BaseNode? _selected;
    private int _level = 1;
    private float _spawnTimer;
    private bool _paused;

    private static readonly Color[] Factions =
    {
        new(52, 160, 255), new(244, 83, 91), new(255, 190, 55), new(157, 104, 245)
    };

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.IsFullScreen = true;
        Content.RootDirectory = "Content";
        IsMouseVisible = false;
        Window.AllowUserResizing = false;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        _graphics.ApplyChanges();
        CreateLevel(_level);
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    private void CreateLevel(int level)
    {
        _bases.Clear();
        _armies.Clear();
        _selected = null;
        int count = Math.Min(9 + level * 2, 30);
        for (int i = 0; i < count; i++)
        {
            float x = 100 + (float)_random.NextDouble() * 1080;
            float y = 100 + (float)_random.NextDouble() * 520;
            int owner = i == 0 ? 0 : i == count - 1 ? 1 : -1;
            _bases.Add(new BaseNode(new Vector2(x, y), owner, owner < 0 ? 12 : 28 + level * 3));
        }
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
            Exit();

        if (_paused) { base.Update(gameTime); return; }
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (var b in _bases.Where(b => b.Owner >= 0))
            b.Troops = Math.Min(999, b.Troops + (int)(dt * (1.2f + _level * .08f)));

        foreach (var army in _armies.ToArray())
        {
            Vector2 delta = army.Target.Position - army.Position;
            float distance = delta.Length();
            float step = 210f * dt;
            if (distance <= step)
            {
                army.Target.Troops -= army.Count;
                if (army.Target.Troops < 0)
                {
                    army.Target.Owner = army.Owner;
                    army.Target.Troops = Math.Abs(army.Target.Troops);
                }
                _armies.Remove(army);
            }
            else army.Position += Vector2.Normalize(delta) * step;
        }

        _spawnTimer += dt;
        if (_spawnTimer > Math.Max(2.0f, 5.5f - _level * .12f))
        {
            _spawnTimer = 0;
            var source = _bases.Where(b => b.Owner == 1 && b.Troops > 12).OrderByDescending(b => b.Troops).FirstOrDefault();
            var target = _bases.Where(b => b.Owner != 1).OrderBy(b => Vector2.DistanceSquared(b.Position, source?.Position ?? Vector2.Zero)).FirstOrDefault();
            if (source != null && target != null) Send(source, target, Math.Max(5, source.Troops / 2));
        }

        HandleTouch();
        if (_bases.Count(b => b.Owner == 0) == 0) CreateLevel(_level);
        if (_bases.All(b => b.Owner == 0))
        {
            _level++;
            CreateLevel(_level);
        }
        base.Update(gameTime);
    }

    private void HandleTouch()
    {
        var touch = Microsoft.Xna.Framework.Input.Touch.TouchPanel.GetState();
        if (touch.Count == 0 || touch[0].State != Microsoft.Xna.Framework.Input.Touch.TouchLocationState.Pressed) return;
        Vector2 p = touch[0].Position;
        var hit = _bases.OrderBy(b => Vector2.DistanceSquared(b.Position, p)).FirstOrDefault(b => Vector2.DistanceSquared(b.Position, p) < 48 * 48);
        if (hit == null) return;
        if (_selected == null)
        {
            if (hit.Owner == 0) _selected = hit;
        }
        else
        {
            if (hit != _selected)
            {
                var sources = _bases.Where(b => b.Owner == 0 && (b == _selected || Vector2.DistanceSquared(b.Position, _selected.Position) < 1)).ToList();
                foreach (var source in sources)
                    if (source.Troops > 1) Send(source, hit, source.Troops * 2 / 3);
            }
            _selected = null;
        }
    }

    private void Send(BaseNode from, BaseNode to, int amount)
    {
        amount = Math.Clamp(amount, 1, Math.Max(1, from.Troops - 1));
        from.Troops -= amount;
        _armies.Add(new Army(from.Position, to, from.Owner, amount));
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(12, 20, 34));
        _batch.Begin();
        // Subtle tactical grid
        for (int x = 0; x < 1280; x += 48) DrawRect(new Rectangle(x, 0, 1, 720), new Color(28, 43, 61));
        for (int y = 0; y < 720; y += 48) DrawRect(new Rectangle(0, y, 1280, 1), new Color(28, 43, 61));

        foreach (var army in _armies)
            DrawCircle(army.Position, 7, Factions[Math.Max(0, army.Owner)]);

        foreach (var b in _bases)
        {
            DrawCircle(b.Position, 38, new Color(3, 8, 16, 150));
            DrawCircle(b.Position, 31, b.Owner < 0 ? new Color(105, 119, 137) : Factions[b.Owner]);
            DrawCircle(b.Position, 23, new Color(18, 29, 45));
            // troop count shown as a simple visual bar to keep the first build asset-free
            float ratio = Math.Clamp(b.Troops / 100f, .08f, 1f);
            DrawRect(new Rectangle((int)b.Position.X - 17, (int)b.Position.Y + 43, 34, 5), new Color(35, 45, 58));
            DrawRect(new Rectangle((int)b.Position.X - 17, (int)b.Position.Y + 43, (int)(34 * ratio), 5), Color.White);
            if (b == _selected) DrawRing(b.Position, 43, Color.White);
        }

        // Header and level indicator
        DrawRect(new Rectangle(24, 22, 260, 48), new Color(22, 36, 54));
        DrawRect(new Rectangle(36, 36, 18, 18), Factions[0]);
        DrawRect(new Rectangle(64, 34, 190, 5), new Color(92, 110, 130));
        DrawRect(new Rectangle(64, 46, Math.Min(190, _level * 8), 5), Color.White);
        DrawRect(new Rectangle(1010, 22, 240, 48), new Color(22, 36, 54));
        DrawRect(new Rectangle(1024, 36, 18, 18), Factions[1]);
        _batch.End();
        base.Draw(gameTime);
    }

    private void DrawRect(Rectangle rect, Color color) => _batch.Draw(_pixel, rect, color);

    private void DrawCircle(Vector2 center, int radius, Color color)
    {
        for (int y = -radius; y <= radius; y += 2)
        {
            int half = (int)Math.Sqrt(radius * radius - y * y);
            DrawRect(new Rectangle((int)center.X - half, (int)center.Y + y, half * 2, 2), color);
        }
    }

    private void DrawRing(Vector2 center, int radius, Color color)
    {
        for (int angle = 0; angle < 360; angle += 5)
        {
            double a = Math.PI * angle / 180;
            DrawRect(new Rectangle((int)(center.X + Math.Cos(a) * radius), (int)(center.Y + Math.Sin(a) * radius), 3, 3), color);
        }
    }

    public void PauseGame() => _paused = true;
    public void ResumeGame() => _paused = false;

    private sealed class BaseNode
    {
        public Vector2 Position { get; }
        public int Owner { get; set; }
        public int Troops { get; set; }
        public BaseNode(Vector2 position, int owner, int troops) { Position = position; Owner = owner; Troops = troops; }
    }

    private sealed class Army
    {
        public Vector2 Position { get; set; }
        public BaseNode Target { get; }
        public int Owner { get; }
        public int Count { get; }
        public Army(Vector2 position, BaseNode target, int owner, int count) { Position = position; Target = target; Owner = owner; Count = count; }
    }
}
