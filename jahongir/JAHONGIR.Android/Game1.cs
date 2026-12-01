using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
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
    private readonly List<ImpactEffect> _impacts = new();
    private readonly List<VisualParticle> _particles = new();
    private Texture2D? _glowTexture;
    private Effect? _glowEffect;
    private float _visualTime;
    private bool _commandDragActive;
    private Vector2 _commandDragStart;
    private Vector2 _commandDragEnd;
    private BaseNode? _commandDragSource;
    private readonly HashSet<BaseNode> _selected = new();
    private readonly Random _random = new(2026);
    private int _level = 1;
    private float _aiTimer;
    private float _campaignBanner = 3f;
    private bool _paused;
    private bool _defeat;
    private bool _transferMode;
    private bool _allAttackMode;
    private float _screenScale = 1f;
    private Vector2 _screenOffset = Vector2.Zero;
    private float _energy = 120f;
    private int _upgradeLevel = 1;
    private readonly int[] _provinceOwners = Enumerable.Repeat(-1, 6).ToArray();
    private readonly Color[] _provinceTint = Enumerable.Repeat(new Color(76, 103, 83), 6).ToArray();
    private readonly Texture2D?[] _provinceMasks = new Texture2D?[6];
    private float _provinceTimer;
    private UnitType _selectedUnitType = UnitType.Infantry;
    private float _introTimer;
    private bool _introComplete;
    private Texture2D? _welcomeLineTexture;
    private Texture2D? _titleTexture;
    private Texture2D? _brandTexture;
    private bool _showSettings;
    private bool _showTechTree;
    private int _techArmy;
    private int _techEconomy;
    private int _techDefense;
    private int _techSpeed;
    private bool _showCampaign;
    private int _missionCaptures;
    private int _campaignWins;
    private int _campaignMedals;
    private readonly Dictionary<string, Texture2D> _hudTextCache = new();
    private const float WorldWidth = 720f;
    private const float WorldHeight = 1600f;
    private float _cameraZoom = 1f;
    private Vector2 _cameraOffset = new(0f, -160f);

    private static readonly string[] Continents = { "AURELIA", "NORTHLAND", "SUNDARA", "AFRICA NOVA", "EASTERN REALMS", "SOUTHERN ISLES" };

    private string CurrentContinent => Continents[(_level - 1) % Continents.Length];

    private static readonly Color[] Factions =
    {
        new(42, 164, 255), new(244, 76, 88), new(255, 184, 54), new(164, 105, 245)
    };

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.IsFullScreen = true;
        _graphics.PreferredBackBufferWidth = 720;
        _graphics.PreferredBackBufferHeight = 1280;
        Content.RootDirectory = "Content";
        IsMouseVisible = false;
        Window.AllowUserResizing = false;
    }

    protected override void Initialize()
    {
        _graphics.ApplyChanges();
        UpdateScreenLayout();
        GameLanguage.Load();
        LoadProgress();
        TouchPanel.EnabledGestures = GestureType.FreeDrag | GestureType.DragComplete;
        CreateLevel(_level);
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        for (int province = 0; province < _provinceMasks.Length; province++)
            _provinceMasks[province] = CreateProvinceMask(province);
        _glowTexture = CreateGlowTexture(64);
        try
        {
            _glowEffect = Content.Load<Effect>("Shaders/Glow");
        }
        catch (ContentLoadException)
        {
            // Keep the additive texture glow as a safe fallback on devices where shader loading fails.
            _glowEffect = null;
        }
        _welcomeLineTexture = CreateAndroidTextTexture("Добро пожаловать", 680, 110, 58);
        _titleTexture = CreateAndroidTextTexture("JAHONGIR", 700, 190, 132);
        _brandTexture = CreateAndroidTextTexture("By SHOHIN TAJIKISTAN", 680, 100, 42);
    }

    private void CreateLevel(int level)
    {
        _bases.Clear();
        Array.Fill(_provinceOwners, -1);
        Array.Fill(_provinceTint, new Color(76, 103, 83));
        _provinceTimer = 0f;
        _armies.Clear();
        _impacts.Clear();
        _particles.Clear();
        _selected.Clear();
        _defeat = false;
        _transferMode = false;
        _allAttackMode = false;
        _energy += 35f;
        _campaignBanner = 3f;
        _showCampaign = false;

        int count = Math.Min(26 + level * 2, 64);
        int enemyCount = Math.Min(2 + level / 4, 3);
        var points = new List<Vector2>();
        // Keep bases separated so every level remains readable on a phone.
        for (int i = 0; i < count; i++)
        {
            Vector2 p = Vector2.Zero;
            for (int attempt = 0; attempt < 90; attempt++)
            {
                p = new Vector2(70 + (float)_random.NextDouble() * 580,
                               150 + (float)_random.NextDouble() * 1300);
                if (points.All(old => Vector2.DistanceSquared(old, p) > 104 * 104)) break;
            }
            points.Add(p);
        }

        int playerCount = 1;
        _bases.Add(new BaseNode(new Vector2(360, 1200), 0, 42 + level * 2, 1.35f));
        for (int e = 0; e < enemyCount; e++)
        {
            Vector2 enemyPosition = e == 0 ? new Vector2(245, 390) : new Vector2(475, 520);
            _bases.Add(new BaseNode(enemyPosition, e + 1, 24 + level * 2, 1.05f + level * .02f));
        }
        for (int i = 0; i < count - enemyCount - 1; i++)
            _bases.Add(new BaseNode(points[i], -1, 9 + level / 3, .82f + (float)_random.NextDouble() * .25f));
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            if (_defeat) { _level = 1; _missionCaptures = 0; CreateLevel(_level); }
            else _paused = !_paused;
        }
        float dt = Math.Min(.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        if (!_introComplete)
        {
            _introTimer += dt;
            if (_introTimer >= 6.4f) _introComplete = true;
            base.Update(gameTime);
            return;
        }
        if (_paused) { base.Update(gameTime); return; }

        _visualTime += dt;
        _campaignBanner = Math.Max(0, _campaignBanner - dt);
        foreach (var impact in _impacts.ToArray())
        {
            impact.Age += dt;
            if (impact.Age >= impact.Duration) _impacts.Remove(impact);
        }
        UpdateVisualParticles(dt);

        foreach (var b in _bases.Where(b => b.Owner >= 0))
        {
            float economyBonus = b.Owner == 0 ? 1f + _techEconomy * .15f : 1f;
            b.Troops = Math.Min(999, b.Troops + b.Production * economyBonus * dt);
        }
        _energy += _bases.Count(b => b.Owner == 0) * .42f * dt;

        UpdateArmies(dt);
        UpdateProvinceTint(dt);
        _provinceTimer += dt;
        if (_provinceTimer >= .8f) { _provinceTimer = 0f; UpdateProvinceControl(); }
        UpdateOpponents(dt);
        HandleTouch();

        if (!_bases.Any(b => b.Owner == 0) && !_defeat) _defeat = true;
        if (_bases.All(b => b.Owner == 0))
        {
            CompleteCampaignMission();
            _level++;
            _missionCaptures = 0;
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
            if (army.LaunchDelay > 0f)
            {
                army.LaunchDelay = Math.Max(0f, army.LaunchDelay - dt);
                continue;
            }
            float researchSpeed = army.Owner == 0 ? 1f + _techSpeed * .10f : 1f;
            float speed = Math.Min(430f, (155f + distance * .55f) * army.SpeedMultiplier * researchSpeed);
            float step = Math.Min(distance, speed * dt);
            if (distance <= Math.Max(step, 2.5f))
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

        _impacts.Add(new ImpactEffect(target.Position, army.Owner));
        SpawnExplosion(target.Position, army.Owner, Math.Clamp(army.Count / 12, 8, 24));
        float fortification = 1f + Math.Max(0, target.Level - 1) * .18f;
        if (target.Owner == 0) fortification *= 1f + _techDefense * .12f;
        float attackResearch = army.Owner == 0 ? 1f + _techArmy * .12f : 1f;
        target.Troops -= army.Count * army.AttackMultiplier * attackResearch / fortification;
        if (target.Troops < 0)
        {
            if (army.Owner == 0 && target.Owner != 0)
            {
                _missionCaptures++;
                SaveProgress();
            }
            target.Owner = army.Owner;
            target.Troops = -target.Troops;
        }
        else if (target.Troops == 0)
        {
            target.Owner = army.Owner;
            target.Troops = 1;
        }
    }

    private void UpdateProvinceTint(float dt)
    {
        for (int province = 0; province < _provinceTint.Length; province++)
        {
            var localBases = _bases.Where(b => b.ProvinceIndex == province).ToList();
            if (localBases.Count == 0) continue;
            float red = 76f, green = 103f, blue = 83f;
            foreach (var factionGroup in localBases.Where(b => b.Owner >= 0).GroupBy(b => b.Owner))
            {
                Color faction = Factions[Math.Clamp(factionGroup.Key, 0, Factions.Length - 1)];
                float weight = factionGroup.Count() / (float)localBases.Count;
                red += (faction.R - 76f) * weight;
                green += (faction.G - 103f) * weight;
                blue += (faction.B - 83f) * weight;
            }
            Color target = new Color((int)Math.Clamp(red, 0, 255), (int)Math.Clamp(green, 0, 255), (int)Math.Clamp(blue, 0, 255));
            _provinceTint[province] = Color.Lerp(_provinceTint[province], target, Math.Clamp(dt * 2.4f, 0f, 1f));
        }
    }

    private void UpdateProvinceControl()
    {
        for (int province = 0; province < _provinceOwners.Length; province++)
        {
            var localBases = _bases.Where(b => b.ProvinceIndex == province).ToList();
            if (localBases.Count == 0) continue;
            var counts = localBases.Where(b => b.Owner >= 0)
                .GroupBy(b => b.Owner).ToDictionary(g => g.Key, g => g.Count());
            if (counts.Count == 0) continue;
            var leader = counts.OrderByDescending(kv => kv.Value).First();
            // A faction must control at least 60% of the province's bases to claim it.
            if (leader.Value < Math.Ceiling(localBases.Count * .6f)) continue;
            if (_provinceOwners[province] == leader.Key) continue;
            int previousOwner = _provinceOwners[province];
            _provinceOwners[province] = leader.Key;
            if (leader.Key == 0 && previousOwner != 0)
            {
                _energy += 35f;
                foreach (var owned in localBases.Where(b => b.Owner == 0))
                    owned.Production += .12f;
                _campaignBanner = 2.2f;
            }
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
            if (target != null) Send(source, target, (int)(source.Troops * .48f), ChooseAiUnitType(faction));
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
            if (values.Length > 3) int.TryParse(values[3], out _techArmy);
            if (values.Length > 4) int.TryParse(values[4], out _techEconomy);
            if (values.Length > 5) int.TryParse(values[5], out _techDefense);
            if (values.Length > 6) int.TryParse(values[6], out _techSpeed);
            if (values.Length > 7) int.TryParse(values[7], out _missionCaptures);
            if (values.Length > 8) int.TryParse(values[8], out _campaignWins);
            if (values.Length > 9) int.TryParse(values[9], out _campaignMedals);
            _missionCaptures = Math.Clamp(_missionCaptures, 0, 1000);
            _campaignWins = Math.Clamp(_campaignWins, 0, 1000000);
            _campaignMedals = Math.Clamp(_campaignMedals, 0, 1000000);
            _techArmy = Math.Clamp(_techArmy, 0, 5);
            _techEconomy = Math.Clamp(_techEconomy, 0, 5);
            _techDefense = Math.Clamp(_techDefense, 0, 5);
            _techSpeed = Math.Clamp(_techSpeed, 0, 5);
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
                _upgradeLevel.ToString(CultureInfo.InvariantCulture),
                _techArmy.ToString(CultureInfo.InvariantCulture),
                _techEconomy.ToString(CultureInfo.InvariantCulture),
                _techDefense.ToString(CultureInfo.InvariantCulture),
                _techSpeed.ToString(CultureInfo.InvariantCulture),
                _missionCaptures.ToString(CultureInfo.InvariantCulture),
                _campaignWins.ToString(CultureInfo.InvariantCulture),
                _campaignMedals.ToString(CultureInfo.InvariantCulture)
            });
        }
        catch { }
    }

    private int CurrentMissionTarget => Math.Min(3 + _level / 2, 12);

    private void CompleteCampaignMission()
    {
        _campaignWins++;
        int baseReward = 75 + _level * 15;
        bool objectiveComplete = _missionCaptures >= CurrentMissionTarget;
        if (objectiveComplete) _campaignMedals++;
        int bonus = objectiveComplete ? 50 + _level * 5 : 0;
        _energy += baseReward + bonus;
        _campaignBanner = 3.5f;
    }

    private void DrawCampaignPanel()
    {
        DrawPanel(new Rectangle(30, 240, 660, 800));
        DrawTextBars(new Vector2(65, 270), "CAMPAIGN MISSIONS", new Color(255, 211, 100), 1.12f);
        DrawTextBars(new Vector2(575, 270), "CLOSE X", Color.White, .72f);
        DrawPanel(new Rectangle(55, 350, 610, 210));
        DrawTextBars(new Vector2(82, 378), "MISSION " + _level + "  /  CONQUEST", Color.White, .92f);
        DrawTextBars(new Vector2(82, 430), "Capture " + CurrentMissionTarget + " enemy or neutral bases", new Color(180, 205, 220), .76f);
        DrawTextBars(new Vector2(82, 474), "Progress  " + Math.Min(_missionCaptures, CurrentMissionTarget) + " / " + CurrentMissionTarget, new Color(255, 211, 100), .9f);
        DrawRect(new Rectangle(82, 520, 520, 10), new Color(35, 53, 68));
        DrawRect(new Rectangle(82, 520, (int)(520f * Math.Clamp(_missionCaptures / (float)CurrentMissionTarget, 0f, 1f)), 10), new Color(71, 190, 133));
        DrawPanel(new Rectangle(55, 585, 610, 150));
        DrawTextBars(new Vector2(82, 610), "VICTORY REWARD", new Color(255, 211, 100), .9f);
        DrawTextBars(new Vector2(82, 653), "+" + (75 + _level * 15) + " ENERGY  |  BONUS +" + (50 + _level * 5), Color.White, .78f);
        DrawTextBars(new Vector2(82, 694), "Medal + bonus require completing the capture objective", new Color(165, 194, 213), .66f);
        DrawTextBars(new Vector2(75, 790), "CAMPAIGN RECORD", new Color(255, 211, 100), .9f);
        DrawTextBars(new Vector2(82, 840), "Victories: " + _campaignWins + "     Medals: " + _campaignMedals, Color.White, .86f);
        DrawTextBars(new Vector2(82, 900), "Mission progress and campaign record are saved", new Color(165, 194, 213), .68f);
    }

    private void UpdateScreenLayout()
    {
        float sx = GraphicsDevice.Viewport.Width / 720f;
        float sy = GraphicsDevice.Viewport.Height / 1280f;
        _screenScale = Math.Max(sx, sy);
        _screenOffset = new Vector2((GraphicsDevice.Viewport.Width - 720f * _screenScale) * .5f,
            (GraphicsDevice.Viewport.Height - 1280f * _screenScale) * .5f);
    }

    private Vector2 ToVirtualScreen(Vector2 point) => (point - _screenOffset) / Math.Max(.001f, _screenScale);
    private Matrix ScreenTransform => Matrix.CreateScale(_screenScale) * Matrix.CreateTranslation(_screenOffset.X, _screenOffset.Y, 0);

    private void SetCameraZoom(float zoom)
    {
        Vector2 screenCenter = new(360f, 640f);
        Vector2 worldCenter = (screenCenter - _cameraOffset) / _cameraZoom;
        _cameraZoom = Math.Clamp(zoom, .65f, 1.8f);
        _cameraOffset = screenCenter - worldCenter * _cameraZoom;
        ClampCamera();
    }
    private void ClampCamera()
    {
        float minX = 720f - WorldWidth * _cameraZoom;
        float minY = 1280f - WorldHeight * _cameraZoom;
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
                if (!_commandDragActive)
                {
                    Vector2 gesturePosition = ToVirtualScreen(gesture.Position);
                    Vector2 gestureDelta = gesture.Delta / Math.Max(.001f, _screenScale);
                    Vector2 possibleStart = gesturePosition - gestureDelta;
                    Vector2 worldStart = (possibleStart - _cameraOffset) / _cameraZoom;
                    var source = _bases.Where(b => b.Owner == 0)
                        .OrderBy(b => Vector2.DistanceSquared(b.Position, worldStart))
                        .FirstOrDefault(b => Vector2.DistanceSquared(b.Position, worldStart) < (58 / _cameraZoom) * (58 / _cameraZoom));
                    if (source != null)
                    {
                        if (!_selected.Contains(source))
                        {
                            _selected.Clear();
                            _selected.Add(source);
                        }
                        _commandDragSource = source;
                        _commandDragStart = source.Position;
                        _commandDragActive = true;
                    }
                }
                if (_commandDragActive)
                    _commandDragEnd = (gesturePosition - _cameraOffset) / _cameraZoom;
                else
                {
                    _cameraOffset += gestureDelta;
                    ClampCamera();
                }
            }
            else if (gesture.GestureType == GestureType.DragComplete && _commandDragActive)
            {
                CompleteCommandDrag(_commandDragEnd);
            }
        }

        var touches = TouchPanel.GetState();
        foreach (var touch in touches)
        {
            if (touch.State != TouchLocationState.Pressed) continue;
            Vector2 p = ToVirtualScreen(touch.Position);
            if (_defeat)
            {
                _level = 1; _energy = 120f; _upgradeLevel = 1; _missionCaptures = 0;
                CreateLevel(_level); SaveProgress(); continue;
            }
            if (_showCampaign)
            {
                if (p.X > 540 && p.Y < 330) _showCampaign = false;
                continue;
            }
            if (p.Y >= 94 && p.Y <= 145 && p.X >= 14 && p.X <= 146)
            {
                _showCampaign = true;
                _showSettings = false;
                _showTechTree = false;
                continue;
            }
            if (p.Y >= 1060 && p.Y <= 1142)
            {
                int unitIndex = Math.Clamp((int)((p.X - 14) / 139f), 0, 4);
                _selectedUnitType = (UnitType)unitIndex;
                continue;
            }
            if (p.Y >= 96 && p.Y <= 150 && p.X >= 520)
            {
                SetCameraZoom(_cameraZoom + (p.X >= 620 ? .15f : -.15f));
                continue;
            }
            if (_showTechTree)
            {
                if (p.Y < 330 && p.X > 560) { _showTechTree = false; continue; }
                if (p.Y >= 350 && p.Y < 920)
                {
                    int techIndex = Math.Clamp((int)((p.Y - 350) / 140), 0, 3);
                    int current = techIndex switch { 0 => _techArmy, 1 => _techEconomy, 2 => _techDefense, _ => _techSpeed };
                    int cost = 50 * (current + 1);
                    if (current < 5 && _energy >= cost)
                    {
                        _energy -= cost;
                        switch (techIndex)
                        {
                            case 0: _techArmy++; break;
                            case 1: _techEconomy++; break;
                            case 2: _techDefense++; break;
                            case 3: _techSpeed++; break;
                        }
                        SaveProgress();
                    }
                    _campaignBanner = current >= 5 ? 1.1f : (_energy < cost ? 1.1f : 1.8f);
                }
                continue;
            }
            if (p.Y < 90 && p.X >= 175 && p.X <= 290) { _showSettings = !_showSettings; continue; }
            if (p.Y < 90 && p.X >= 298 && p.X <= 468) { _showTechTree = true; _showSettings = false; continue; }
            if (_showSettings)
            {
                if (p.X >= 35 && p.X <= 685 && p.Y >= 250 && p.Y < 1050)
                {
                    int languageIndex = Math.Clamp((int)((p.Y - 310) / 62), 0, GameLanguage.Languages.Length - 1);
                    GameLanguage.Set(GameLanguage.Languages[languageIndex].Code);
                }
                _showSettings = false;
                continue;
            }
            if (p.Y >= 1160 && p.X >= 470)
            {
                var baseToUpgrade = _selected.FirstOrDefault(b => b.Owner == 0);
                if (baseToUpgrade == null) { _campaignBanner = 1.2f; continue; }
                int cost = 40 * baseToUpgrade.Level;
                if (_energy < cost || baseToUpgrade.Level >= 5) { _campaignBanner = 1.2f; continue; }
                _energy -= cost;
                baseToUpgrade.Level++;
                baseToUpgrade.Production += .28f;
                baseToUpgrade.Troops = Math.Min(999, baseToUpgrade.Troops + 8 * baseToUpgrade.Level);
                _upgradeLevel = Math.Max(_upgradeLevel, baseToUpgrade.Level);
                SaveProgress(); continue;
            }
            if (p.Y >= 1160 && p.X >= 235 && p.X < 470)
            {
                _allAttackMode = !_allAttackMode;
                _selected.Clear();
                _transferMode = false;
                _campaignBanner = 1.5f;
                continue;
            }

            Vector2 worldPoint = (p - _cameraOffset) / _cameraZoom;
            var hit = _bases.OrderBy(b => Vector2.DistanceSquared(b.Position, worldPoint))
                .FirstOrDefault(b => Vector2.DistanceSquared(b.Position, worldPoint) < (52 / _cameraZoom) * (52 / _cameraZoom));
            if (hit == null) { _selected.Clear(); continue; }

            if (hit.Owner == 0)
            {
                if (!_selected.Add(hit)) _selected.Remove(hit);
            }
            else if (_selected.Count > 0)
            {
                LaunchSelectedAt(hit);
            }
            else if (_allAttackMode && hit.Owner != 0)
            {
                LaunchAllAt(hit);
            }
        }
    }

    private void CompleteCommandDrag(Vector2 worldTarget)
    {
        _commandDragActive = false;
        _commandDragSource = null;
        var target = _bases.OrderBy(b => Vector2.DistanceSquared(b.Position, worldTarget))
            .FirstOrDefault(b => Vector2.DistanceSquared(b.Position, worldTarget) < 68 * 68);
        if (target != null && target.Owner != 0 && _selected.Count > 0)
            LaunchSelectedAt(target);
    }

    private void LaunchSelectedAt(BaseNode target)
    {
        foreach (var source in _selected.ToArray())
            if (source.Owner == 0 && source != target && source.Troops >= 2)
                Send(source, target, Math.Max(1, (int)(source.Troops * .68f)), _selectedUnitType);
        _selected.Clear();
        _transferMode = false;
    }

    private void LaunchAllAt(BaseNode target)
    {
        foreach (var source in _bases.Where(b => b.Owner == 0 && b != target && b.Troops >= 2).ToArray())
            Send(source, target, Math.Max(1, (int)(source.Troops * .68f)), _selectedUnitType);
        _allAttackMode = false;
        _campaignBanner = 1.8f;
    }

    private UnitType ChooseAiUnitType(int faction)
    {
        return (UnitType)((_level + faction * 2) % 5);
    }

    private void Send(BaseNode from, BaseNode to, int amount, UnitType unitType)
    {
        amount = Math.Clamp(amount, 1, Math.Max(1, (int)from.Troops - 1));
        from.Troops -= amount;
        // Every sent soldier is a separate moving dot, released in a short stream.
        for (int i = 0; i < amount; i++)
            _armies.Add(new Army(from.Position, to, from.Owner, 1, unitType, Math.Min(i * .022f, 1.6f)));
        // Brief launch flash and trail particles make simultaneous multi-base orders readable.
        SpawnExplosion(from.Position, from.Owner, 5);
        _impacts.Add(new ImpactEffect(from.Position, from.Owner));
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
        UpdateScreenLayout();
        var worldTransform = Matrix.CreateScale(_cameraZoom) * Matrix.CreateTranslation(_cameraOffset.X, _cameraOffset.Y, 0) * ScreenTransform;
        if (_glowTexture != null)
        {
            if (_glowEffect != null)
            {
                _glowEffect.Parameters["Time"].SetValue(_visualTime);
                _glowEffect.Parameters["GlowStrength"].SetValue(1.12f);
            }
            _batch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp,
                effect: _glowEffect, transformMatrix: worldTransform);
            foreach (var b in _bases)
            {
                Color faction = b.Owner < 0 ? new Color(90, 115, 140, 65) : Factions[Math.Clamp(b.Owner, 0, 3)];
                float pulse = .88f + .12f * (float)Math.Sin(_visualTime * 2.8f + b.Position.X * .01f);
                int size = (int)(132 * pulse);
                _batch.Draw(_glowTexture, new Rectangle((int)b.Position.X - size / 2, (int)b.Position.Y - size / 2, size, size), new Color((int)faction.R, (int)faction.G, (int)faction.B, 72));
            }
            foreach (var army in _armies)
            {
                Color faction = Factions[Math.Clamp(army.Owner, 0, Factions.Length - 1)];
                _batch.Draw(_glowTexture, new Rectangle((int)army.Position.X - 30, (int)army.Position.Y - 30, 60, 60), new Color((int)faction.R, (int)faction.G, (int)faction.B, 95));
            }
            foreach (var impact in _impacts)
            {
                float fade = 1f - Math.Clamp(impact.Age / impact.Duration, 0f, 1f);
                int size = 170;
                _batch.Draw(_glowTexture, new Rectangle((int)impact.Position.X - size / 2, (int)impact.Position.Y - size / 2, size, size), new Color(255, 125, 45, (int)(145 * fade)));
            }
            _batch.End();
        }
        _batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: worldTransform);

        // Stylized vertical battlefield map with forest belts, ridges and a winding river.
        DrawCircle(new Vector2(150, 360), 190, new Color(43, 83, 62, 95));
        DrawCircle(new Vector2(540, 700), 220, new Color(54, 91, 65, 82));
        DrawCircle(new Vector2(180, 1110), 205, new Color(73, 89, 55, 78));
        DrawCircle(new Vector2(540, 1320), 170, new Color(42, 82, 66, 88));
        DrawCircle(new Vector2(585, 260), 90, new Color(91, 105, 73, 65));
        DrawLine(new Vector2(40, 650), new Vector2(260, 760), new Color(31, 105, 143, 125), 24);
        DrawLine(new Vector2(260, 760), new Vector2(430, 850), new Color(31, 105, 143, 125), 24);
        DrawLine(new Vector2(430, 850), new Vector2(680, 930), new Color(31, 105, 143, 125), 24);
        for (int i = 0; i < 34; i++)
        {
            float fx = 35 + (i * 97 % 650);
            float fy = 180 + (i * 173 % 1350);
            DrawCircle(new Vector2(fx, fy), 10 + (i % 3) * 3, new Color(40, 94, 63, 115));
            DrawCircle(new Vector2(fx - 3, fy - 4), 4, new Color(91, 135, 83, 115));
        }

        // World-map inspired terrain: deep ocean, continent silhouettes, islands and mountain chains.
        DrawRect(new Rectangle(0, 0, 720, 1600), new Color(9, 39, 57, 255));
        // Western continent
        DrawCircle(new Vector2(105, 270), 105, new Color(75, 105, 75, 210));
        DrawCircle(new Vector2(175, 340), 95, new Color(75, 105, 75, 210));
        DrawCircle(new Vector2(95, 420), 72, new Color(75, 105, 75, 210));
        DrawCircle(new Vector2(210, 475), 62, new Color(75, 105, 75, 210));
        // Central continent and peninsula
        DrawCircle(new Vector2(350, 440), 112, new Color(83, 111, 73, 210));
        DrawCircle(new Vector2(425, 535), 90, new Color(83, 111, 73, 210));
        DrawCircle(new Vector2(345, 585), 75, new Color(83, 111, 73, 210));
        // Eastern continent
        DrawCircle(new Vector2(535, 285), 105, new Color(79, 107, 73, 210));
        DrawCircle(new Vector2(595, 390), 93, new Color(79, 107, 73, 210));
        DrawCircle(new Vector2(520, 475), 78, new Color(79, 107, 73, 210));
        DrawCircle(new Vector2(610, 540), 48, new Color(79, 107, 73, 210));
        // Southern landmass
        DrawCircle(new Vector2(170, 870), 90, new Color(82, 109, 72, 205));
        DrawCircle(new Vector2(220, 965), 68, new Color(82, 109, 72, 205));
        DrawCircle(new Vector2(500, 1040), 112, new Color(78, 105, 72, 205));
        DrawCircle(new Vector2(570, 1130), 75, new Color(78, 105, 72, 205));
        // Islands, mountain ridges and rivers
        for (int i = 0; i < 16; i++)
        {
            float ix = 55 + (i * 139 % 610);
            float iy = 650 + (i * 97 % 780);
            DrawCircle(new Vector2(ix, iy), 13 + i % 4 * 5, new Color(89, 119, 78, 185));
        }
        for (int i = 0; i < 9; i++)
        {
            float mx = 80 + i * 68;
            float my = 315 + (i % 3) * 56;
            DrawRing(new Vector2(mx, my), 17 + i % 3 * 5, new Color(185, 190, 165, 105), 3);
            DrawCircle(new Vector2(mx, my), 6, new Color(190, 194, 170, 125));
        }
        DrawLine(new Vector2(85, 700), new Vector2(245, 760), new Color(48, 142, 177, 175), 8);
        DrawLine(new Vector2(245, 760), new Vector2(380, 835), new Color(48, 142, 177, 175), 8);
        DrawLine(new Vector2(380, 835), new Vector2(555, 900), new Color(48, 142, 177, 175), 8);

        // World landmarks: cities, fortified capitals, ports and distinct biome clusters.
        DrawWorldLandmarks();

        // Irregular, individually tinted province masks: no rectangular territory overlays.
        for (int province = 0; province < 6; province++)
        {
            int px = (province % 3) * 240;
            int py = (province / 3) * 800;
            if (_provinceMasks[province] != null)
                _batch.Draw(_provinceMasks[province]!, new Rectangle(px, py, 240, 800), _provinceTint[province]);
            Vector2[] outline = GetProvinceOutline(province);
            Color edge = Color.Lerp(new Color(145, 177, 184, 65), _provinceTint[province], .38f);
            for (int i = 0; i < outline.Length; i++)
                DrawLine(outline[i] + new Vector2(px, py), outline[(i + 1) % outline.Length] + new Vector2(px, py), edge, 2);
        }

        for (int i = 0; i < _bases.Count; i++)
        {
            var a = _bases[i];
            var nearest = _bases.Where(b => b != a)
                .OrderBy(b => Vector2.DistanceSquared(a.Position, b.Position)).Take(2);
            foreach (var b in nearest)
                DrawLine(a.Position, b.Position, new Color(48, 73, 91, 75), 2);
        }

        // Individual round soldiers stream from each base toward their selected target.
        foreach (var army in _armies)
            DrawArmyDot(army);

        foreach (var b in _bases)
        {
            DrawMilitaryBase(b);
            if (_selected.Contains(b))
            {
                float pulse = 1f + .08f * (float)Math.Sin(_visualTime * 5f);
                DrawRing(b.Position, (int)(58 * pulse), new Color(255, 218, 112, 235), 4);
                DrawRing(b.Position, (int)(67 * pulse), new Color(255, 218, 112, 100), 2);
            }
        }

        foreach (var impact in _impacts)
            DrawImpact(impact);
        foreach (var particle in _particles)
            DrawVisualParticle(particle);
        if (_commandDragActive)
        {
            DrawLine(_commandDragStart, _commandDragEnd, new Color(110, 215, 255, 220), 5);
            DrawCircle(_commandDragEnd, 12, new Color(110, 215, 255, 105));
            DrawRing(_commandDragEnd, 18, new Color(185, 235, 255, 210), 2);
        }

        _batch.End();
        _batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: ScreenTransform);

        // Portrait HUD: compact command panels at the top and thumb-friendly controls at the bottom.
        DrawPanel(new Rectangle(14, 16, 132, 66));
        DrawNumber(new Vector2(28, 34), _level, Color.White, 1.8f);
        DrawTextBars(new Vector2(65, 39), GameLanguage.Get("level"), new Color(160, 185, 205), .72f);
        DrawPanel(new Rectangle(154, 16, 136, 66));
        DrawTextBars(new Vector2(170, 39), GameLanguage.Get("settings"), Color.White, .78f);
        DrawPanel(new Rectangle(298, 16, 170, 66));
        DrawNumber(new Vector2(312, 34), (int)_energy, new Color(255, 204, 93), 1.35f);
        DrawTextBars(new Vector2(370, 39), "TECH", new Color(160, 185, 205), .72f);
        int owned = _bases.Count(b => b.Owner == 0);
        DrawPanel(new Rectangle(476, 16, 230, 66));
        DrawNumber(new Vector2(490, 34), owned, Factions[0], 1.7f);
        DrawTextBars(new Vector2(535, 39), GameLanguage.Get("bases"), new Color(160, 185, 205), .78f);
        DrawPanel(new Rectangle(14, 94, 300, 46));
        DrawTextBars(new Vector2(27, 106), CurrentContinent + "  •  " + GameLanguage.Get("campaign"), new Color(255, 211, 100), .76f);        DrawPanel(new Rectangle(520, 94, 186, 46));
        DrawTextBars(new Vector2(536, 106), "ZOOM  -   +", Color.White, .82f);
        DrawPanel(new Rectangle(14, 1060, 692, 82));
        string[] unitLabels = { "INF", "TANK", "ART", "AIR", "NAVY" };
        for (int i = 0; i < unitLabels.Length; i++)
        {
            int x = 18 + i * 139;
            bool activeUnit = (int)_selectedUnitType == i;
            DrawPanel(new Rectangle(x, 1068, 132, 64));
            DrawTextBars(new Vector2(x + 8, 1090), unitLabels[i], activeUnit ? new Color(255, 211, 100) : new Color(195, 211, 224), .9f);
            if (activeUnit) DrawRect(new Rectangle(x + 8, 1123, 116, 3), new Color(255, 195, 83));
        }
        DrawPanel(new Rectangle(14, 1160, 220, 94));
        DrawTextBars(new Vector2(30, 1188), GameLanguage.Get("attack_hint"), Color.White, .72f);
        DrawPanel(new Rectangle(250, 1160, 220, 94));
        DrawTextBars(new Vector2(270, 1188), _allAttackMode ? "TAP ENEMY BASE" : "ATTACK ALL BASES", _allAttackMode ? new Color(255, 211, 100) : Color.White, .78f);
        DrawPanel(new Rectangle(486, 1160, 220, 94));
        var selectedUpgradeBase = _selected.FirstOrDefault(b => b.Owner == 0);
        int nextUpgradeCost = selectedUpgradeBase == null ? 0 : 40 * selectedUpgradeBase.Level;
        DrawTextBars(new Vector2(502, 1182), selectedUpgradeBase == null ? "SELECT BASE" : "UPGRADE  Lv." + selectedUpgradeBase.Level, Color.White, .66f);
        DrawNumber(new Vector2(630, 1210), nextUpgradeCost, new Color(255, 204, 93), .9f);

        if (_showSettings) DrawSettingsPanel();
        if (_showTechTree) DrawTechTreePanel();
        if (_showCampaign) DrawCampaignPanel();

        if (_campaignBanner > 0)
        {
            DrawPanel(new Rectangle(180, 160, 360, 58));
            DrawTextBars(new Vector2(210, 174), CurrentContinent, new Color(255, 211, 100), .9f);
            DrawTextBars(new Vector2(210, 195), GameLanguage.Get("campaign") + "  " + _level.ToString(), Color.White, .78f);
        }
        if (_defeat)
        {
            DrawPanel(new Rectangle(70, 540, 580, 180));
            DrawTextBars(new Vector2(210, 585), GameLanguage.Get("defeat"), new Color(255, 110, 110), 2f);
            DrawTextBars(new Vector2(145, 650), GameLanguage.Get("restart"), Color.White, 1f);
        }
        _batch.End();
        base.Draw(gameTime);
    }

    // One reusable radial texture keeps additive light effects inexpensive on mobile GPUs.
    private Texture2D CreateGlowTexture(int size)
    {
        var texture = new Texture2D(GraphicsDevice, size, size);
        var pixels = new Color[size * size];
        float center = (size - 1) * .5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - center) / center, dy = (y - center) / center;
            float a = Math.Clamp(1f - MathF.Sqrt(dx * dx + dy * dy), 0f, 1f);
            a = a * a * (3f - 2f * a);
            pixels[y * size + x] = new Color(255, 255, 255, (int)(a * 255));
        }
        texture.SetData(pixels);
        return texture;
    }

    private void SpawnExplosion(Vector2 position, int owner, int count)
    {
        Color faction = Factions[Math.Clamp(owner, 0, Factions.Length - 1)];
        for (int i = 0; i < count && _particles.Count < 180; i++)
        {
            float angle = (float)(_random.NextDouble() * Math.PI * 2);
            float speed = 35f + (float)_random.NextDouble() * 145f;
            Vector2 velocity = new(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed);
            float life = .28f + (float)_random.NextDouble() * .55f;
            Color color = i % 3 == 0 ? new Color(255, 205, 125) : faction;
            _particles.Add(new VisualParticle(position, velocity, color, life, 2f + (float)_random.NextDouble() * 3f));
        }
    }

    private void UpdateVisualParticles(float dt)
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            particle.Age += dt;
            if (particle.Age >= particle.Lifetime) { _particles.RemoveAt(i); continue; }
            particle.Position += particle.Velocity * dt;
            particle.Velocity *= MathF.Max(0f, 1f - dt * 2.8f);
        }
    }

    private void DrawVisualParticle(VisualParticle particle)
    {
        float fade = 1f - Math.Clamp(particle.Age / particle.Lifetime, 0f, 1f);
        int size = Math.Max(1, (int)(particle.Size * fade));
        int alpha = (int)(220 * fade);
        DrawRect(new Rectangle((int)particle.Position.X - size / 2, (int)particle.Position.Y - size / 2, size, size),
            new Color((int)particle.Color.R, (int)particle.Color.G, (int)particle.Color.B, alpha));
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
        GraphicsDevice.Clear(new Color(4, 9, 19));
        UpdateScreenLayout();
        _batch.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.LinearClamp, transformMatrix: ScreenTransform);

        // Vertical cinematic intro: orbiting lights converge on the gold title.
        for (int x = 0; x < 720; x += 40)
            DrawRect(new Rectangle(x, 0, 1, 1280), new Color(35, 68, 90, 42));
        for (int y = 0; y < 1280; y += 40)
            DrawRect(new Rectangle(0, y, 720, 1), new Color(35, 68, 90, 42));

        for (int i = 0; i < 30; i++)
        {
            float phase = _introTimer * (.55f + i * .018f) + i * 1.37f;
            float radius = 120 + (i % 5) * 42;
            float x = 360 + (float)Math.Cos(phase) * radius;
            float y = 620 + (float)Math.Sin(phase * .83f) * radius * 1.25f;
            int dot = 2 + i % 3;
            DrawCircle(new Vector2(x, y), dot + 7, new Color(42, 155, 220, 20));
            DrawCircle(new Vector2(x, y), dot, new Color(112, 211, 255, 190));
        }

        float orbit = 1f + (float)Math.Sin(_introTimer * 1.8f) * .05f;
        DrawCircle(new Vector2(360, 625), (int)(180 * orbit), new Color(30, 116, 166, 24));
        DrawRing(new Vector2(360, 625), (int)(176 * orbit), new Color(68, 180, 232, 125), 3);
        DrawRing(new Vector2(360, 625), (int)(194 * orbit), new Color(218, 170, 74, 65), 2);

        float welcomeT = Math.Clamp((_introTimer - .35f) / .9f, 0f, 1f);
        float titleT = Math.Clamp((_introTimer - 1.45f) / 1.15f, 0f, 1f);
        float brandT = Math.Clamp((_introTimer - 2.9f) / 1.0f, 0f, 1f);
        float titlePulse = 1f + (float)Math.Sin(_introTimer * 2.1f) * .025f;
        int welcomeY = 340 + (int)((1f - welcomeT) * 32);
        int titleW = (int)(690 * titlePulse * titleT);
        int titleH = (int)(190 * titlePulse * titleT);
        int brandY = 820 + (int)((1f - brandT) * 28);

        if (_welcomeLineTexture != null)
            _batch.Draw(_welcomeLineTexture, new Rectangle(20, welcomeY, 680, 110),
                new Color((byte)225, (byte)239, (byte)250, (byte)(255 * welcomeT)));
        if (_titleTexture != null && titleW > 0)
        {
            _batch.Draw(_titleTexture, new Rectangle(360 - titleW / 2, 625 - titleH / 2, titleW, titleH),
                new Color((byte)255, (byte)207, (byte)91, (byte)(255 * titleT)));
            DrawRing(new Vector2(360, 625), 218 + (int)(Math.Sin(_introTimer * 1.4f) * 9),
                new Color(255, 190, 70, (int)(115 * titleT)), 3);
        }
        if (_brandTexture != null)
            _batch.Draw(_brandTexture, new Rectangle(20, brandY, 680, 100),
                new Color((byte)216, (byte)226, (byte)238, (byte)(255 * brandT)));

        float barWidth = 300 * Math.Clamp(_introTimer / 6.4f, 0f, 1f);
        DrawRect(new Rectangle(210, 1080, 300, 4), new Color(42, 68, 88));
        DrawRect(new Rectangle(210, 1080, (int)barWidth, 4), new Color(255, 195, 83));
        DrawTextBars(new Vector2(245, 900), CurrentContinent + "  •  CONTINENT CAMPAIGN", new Color(255, 211, 100), .78f);
        _batch.End();
    }

    private void DrawPanel(Rectangle r)
    {
        DrawRect(new Rectangle(r.X + 4, r.Y + 5, r.Width, r.Height), new Color(0, 0, 0, 105));
        DrawRect(r, new Color(13, 27, 42, 242));
        DrawRect(new Rectangle(r.X, r.Y, r.Width, 2), new Color(83, 121, 148));
        DrawRect(new Rectangle(r.X + 2, r.Y + 3, r.Width - 4, 1), new Color(35, 61, 80));
        DrawRect(new Rectangle(r.X, r.Bottom - 2, r.Width, 2), new Color(5, 13, 23));
        DrawRect(new Rectangle(r.X, r.Y, 3, r.Height), new Color(43, 94, 126));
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
    // Six organic map regions. Each mask is rasterized once and tinted smoothly as ownership changes.
    private static Vector2[] GetProvinceOutline(int province)
    {
        return province switch
        {
            0 => new[] { new Vector2(12,55), new Vector2(48,25), new Vector2(105,38), new Vector2(158,18), new Vector2(224,48), new Vector2(211,126), new Vector2(235,205), new Vector2(214,284), new Vector2(232,365), new Vector2(205,438), new Vector2(230,525), new Vector2(202,608), new Vector2(225,700), new Vector2(178,778), new Vector2(103,755), new Vector2(35,790), new Vector2(8,718), new Vector2(25,640), new Vector2(6,555), new Vector2(29,470), new Vector2(9,385), new Vector2(27,300), new Vector2(5,215), new Vector2(28,132) },
            1 => new[] { new Vector2(20,35), new Vector2(92,15), new Vector2(148,42), new Vector2(220,22), new Vector2(236,100), new Vector2(213,180), new Vector2(237,260), new Vector2(218,345), new Vector2(232,425), new Vector2(207,510), new Vector2(234,595), new Vector2(210,685), new Vector2(224,765), new Vector2(145,785), new Vector2(82,760), new Vector2(18,790), new Vector2(4,710), new Vector2(24,625), new Vector2(5,540), new Vector2(26,455), new Vector2(7,370), new Vector2(27,285), new Vector2(8,200), new Vector2(30,115) },
            2 => new[] { new Vector2(15,45), new Vector2(72,18), new Vector2(135,35), new Vector2(193,16), new Vector2(229,62), new Vector2(213,145), new Vector2(235,225), new Vector2(211,310), new Vector2(232,395), new Vector2(209,480), new Vector2(235,565), new Vector2(210,650), new Vector2(228,735), new Vector2(164,785), new Vector2(100,760), new Vector2(30,790), new Vector2(6,720), new Vector2(26,635), new Vector2(5,550), new Vector2(27,465), new Vector2(7,380), new Vector2(28,295), new Vector2(6,210), new Vector2(29,125) },
            3 => new[] { new Vector2(18,25), new Vector2(75,45), new Vector2(145,17), new Vector2(220,40), new Vector2(235,120), new Vector2(210,205), new Vector2(233,290), new Vector2(208,375), new Vector2(230,460), new Vector2(207,545), new Vector2(234,630), new Vector2(205,715), new Vector2(174,785), new Vector2(98,760), new Vector2(27,790), new Vector2(5,710), new Vector2(25,625), new Vector2(6,540), new Vector2(28,455), new Vector2(8,370), new Vector2(29,285), new Vector2(7,200), new Vector2(30,115) },
            4 => new[] { new Vector2(10,42), new Vector2(65,15), new Vector2(132,38), new Vector2(195,16), new Vector2(228,70), new Vector2(212,155), new Vector2(235,240), new Vector2(210,325), new Vector2(233,410), new Vector2(207,495), new Vector2(231,580), new Vector2(211,665), new Vector2(225,750), new Vector2(155,785), new Vector2(88,760), new Vector2(20,790), new Vector2(5,715), new Vector2(27,630), new Vector2(6,545), new Vector2(28,460), new Vector2(7,375), new Vector2(29,290), new Vector2(8,205), new Vector2(30,120) },
            _ => new[] { new Vector2(18,32), new Vector2(82,16), new Vector2(145,40), new Vector2(218,18), new Vector2(236,95), new Vector2(213,180), new Vector2(235,265), new Vector2(211,350), new Vector2(232,435), new Vector2(208,520), new Vector2(235,605), new Vector2(208,690), new Vector2(224,770), new Vector2(150,785), new Vector2(83,758), new Vector2(16,790), new Vector2(5,710), new Vector2(27,625), new Vector2(7,540), new Vector2(28,455), new Vector2(7,370), new Vector2(29,285), new Vector2(8,200), new Vector2(30,115) }
        };
    }

    private Texture2D CreateProvinceMask(int province)
    {
        const int width = 240;
        const int height = 800;
        Vector2[] polygon = GetProvinceOutline(province);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inside = false;
                for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                {
                    Vector2 a = polygon[i];
                    Vector2 b = polygon[j];
                    if (((a.Y > y) != (b.Y > y)) &&
                        (x < (b.X - a.X) * (y - a.Y) / ((b.Y - a.Y) + .0001f) + a.X))
                        inside = !inside;
                }
                if (inside)
                {
                    // A soft alpha ramp at the edge avoids a harsh, blocky paint boundary.
                    int edgeFade = 150;
                    for (int i = 0; i < polygon.Length; i++)
                    {
                        Vector2 a = polygon[i];
                        Vector2 b = polygon[(i + 1) % polygon.Length];
                        Vector2 ab = b - a;
                        float lengthSq = Math.Max(.001f, ab.LengthSquared());
                        float t = Math.Clamp(Vector2.Dot(new Vector2(x, y) - a, ab) / lengthSq, 0f, 1f);
                        float distance = Vector2.Distance(new Vector2(x, y), a + ab * t);
                        if (distance < 2.5f) edgeFade = Math.Min(edgeFade, (int)(150 * distance / 2.5f));
                    }
                    pixels[y * width + x] = new Color(255, 255, 255, edgeFade);
                }
            }
        }
        var texture = new Texture2D(GraphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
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
    // Industrial command-centre art built from layered metal plates and illuminated details.
    private void DrawWorldLandmarks()
    {
        // Dense forest belts on the western and eastern continents.
        foreach (var p in new[] {
            new Vector2(112, 320), new Vector2(145, 350), new Vector2(175, 385),
            new Vector2(530, 320), new Vector2(570, 355), new Vector2(548, 420),
            new Vector2(505, 1060), new Vector2(540, 1090), new Vector2(565, 1120)
        })
        {
            DrawCircle(p, 17, new Color(27, 68, 48, 185));
            DrawCircle(p + new Vector2(-3, -4), 9, new Color(76, 126, 75, 210));
            DrawCircle(p + new Vector2(4, 3), 6, new Color(45, 94, 59, 220));
        }

        // Desert plateaus and pale rocky highlands.
        DrawCircle(new Vector2(205, 905), 54, new Color(173, 139, 83, 105));
        DrawCircle(new Vector2(235, 930), 31, new Color(196, 161, 99, 100));
        DrawCircle(new Vector2(585, 1070), 48, new Color(171, 139, 92, 95));
        DrawCircle(new Vector2(555, 1100), 25, new Color(202, 170, 112, 90));

        // Mountain chains use layered peaks so they remain readable when zoomed out.
        for (int i = 0; i < 7; i++)
        {
            Vector2 peak = new(300 + i * 28, 470 + (i % 2) * 25);
            DrawLine(peak + new Vector2(-17, 15), peak, new Color(67, 79, 82, 220), 7);
            DrawLine(peak, peak + new Vector2(18, 15), new Color(67, 79, 82, 220), 7);
            DrawLine(peak + new Vector2(-5, 3), peak, new Color(205, 213, 205, 210), 3);
        }
        for (int i = 0; i < 5; i++)
        {
            Vector2 peak = new(105 + i * 27, 820 + (i % 2) * 18);
            DrawLine(peak + new Vector2(-14, 13), peak, new Color(75, 84, 79, 205), 6);
            DrawLine(peak, peak + new Vector2(15, 13), new Color(75, 84, 79, 205), 6);
            DrawLine(peak + new Vector2(-4, 3), peak, new Color(205, 213, 205, 190), 2);
        }

        // City and capital markers.
        DrawCityLandmark(new Vector2(155, 390), true);
        DrawCityLandmark(new Vector2(385, 545), true);
        DrawCityLandmark(new Vector2(565, 445), true);
        DrawCityLandmark(new Vector2(205, 965), false);
        DrawCityLandmark(new Vector2(520, 1140), true);

        // Fortresses guard mountain passes and coastal approaches.
        DrawFortressLandmark(new Vector2(250, 515));
        DrawFortressLandmark(new Vector2(455, 600));
        DrawFortressLandmark(new Vector2(610, 505));

        // Small harbours make the island and naval regions visually distinct.
        DrawPortLandmark(new Vector2(285, 675));
        DrawPortLandmark(new Vector2(455, 770));
        DrawPortLandmark(new Vector2(650, 925));
    }

    private void DrawCityLandmark(Vector2 p, bool capital)
    {
        Color stone = capital ? new Color(220, 190, 117, 230) : new Color(177, 190, 194, 210);
        DrawCircle(p, capital ? 24 : 18, new Color(5, 16, 24, 120));
        DrawRect(new Rectangle((int)p.X - 13, (int)p.Y - 7, 26, 18), new Color(42, 57, 65));
        DrawRect(new Rectangle((int)p.X - 9, (int)p.Y - 15, 8, 8), stone);
        DrawRect(new Rectangle((int)p.X + 2, (int)p.Y - 18, 8, 11), stone);
        DrawRect(new Rectangle((int)p.X - 4, (int)p.Y - 1, 8, 12), new Color(19, 34, 43));
        if (capital)
        {
            DrawRing(p, 27, new Color(255, 210, 112, 175), 2);
            DrawLine(p + new Vector2(0, -18), p + new Vector2(0, -31), stone, 2);
            DrawCircle(p + new Vector2(0, -33), 3, new Color(255, 205, 88));
        }
    }

    private void DrawFortressLandmark(Vector2 p)
    {
        Color stone = new(153, 169, 174, 220);
        DrawCircle(p, 21, new Color(5, 16, 24, 115));
        DrawRect(new Rectangle((int)p.X - 16, (int)p.Y - 10, 32, 22), new Color(52, 67, 75));
        DrawRect(new Rectangle((int)p.X - 20, (int)p.Y - 19, 9, 15), stone);
        DrawRect(new Rectangle((int)p.X - 4, (int)p.Y - 24, 9, 20), stone);
        DrawRect(new Rectangle((int)p.X + 11, (int)p.Y - 19, 9, 15), stone);
        DrawRect(new Rectangle((int)p.X - 3, (int)p.Y + 1, 7, 11), new Color(18, 31, 40));
        DrawRing(p, 25, new Color(178, 197, 202, 155), 2);
    }

    private void DrawPortLandmark(Vector2 p)
    {
        DrawCircle(p, 16, new Color(6, 23, 35, 130));
        DrawLine(p + new Vector2(-14, 7), p + new Vector2(14, 7), new Color(185, 197, 193, 220), 4);
        DrawLine(p + new Vector2(-8, 2), p + new Vector2(-8, -13), new Color(204, 211, 204, 220), 3);
        DrawLine(p + new Vector2(-6, -10), p + new Vector2(9, -1), new Color(205, 188, 137, 220), 3);
        DrawLine(p + new Vector2(9, -1), p + new Vector2(9, 7), new Color(185, 197, 193, 220), 3);
        DrawLine(p + new Vector2(-17, 13), p + new Vector2(17, 13), new Color(54, 137, 164, 190), 2);
    }

    private void DrawMilitaryBase(BaseNode b)
    {
        Color faction = b.Owner < 0 ? new Color(115, 132, 150) : Factions[Math.Clamp(b.Owner, 0, 3)];
        Vector2 p = b.Position;
        Color steel = new(79, 101, 120);
        Color darkSteel = new(22, 36, 51);
        DrawCircle(p + new Vector2(0, 8), 47, new Color(0, 0, 0, 125));
        DrawRing(p, 43, new Color(8, 18, 29), 5);
        DrawRing(p, 39, new Color(95, 119, 139), 3);
        DrawCircle(p, 34, darkSteel);
        DrawRing(p, 32, faction, 4);
        // Fortress and city tiers add visible defensive structures.
        if (b.Level >= 2) DrawRing(p, 47, new Color(185, 202, 214, 190), 3);
        if (b.Level >= 3)
        {
            for (int i = 0; i < 4; i++)
            {
                float turretAngle = (float)(Math.PI * .25 + i * Math.PI * .5);
                Vector2 turret = p + new Vector2((float)Math.Cos(turretAngle) * 37, (float)Math.Sin(turretAngle) * 37);
                DrawCircle(turret, 5, new Color(188, 203, 216));
                DrawCircle(turret, 2, faction);
            }
        }
        if (b.Level >= 5) DrawRing(p, 54, new Color(255, 205, 92, 210), 3);
        // Four reinforced corner plates.
        for (int i = 0; i < 4; i++)
        {
            float a = (float)(Math.PI * .25 + i * Math.PI * .5);
            Vector2 q = p + new Vector2((float)Math.Cos(a) * 25, (float)Math.Sin(a) * 25);
            DrawRect(new Rectangle((int)q.X - 7, (int)q.Y - 5, 14, 10), steel);
            DrawRect(new Rectangle((int)q.X - 5, (int)q.Y - 4, 10, 2), new Color(175, 194, 207));
        }
        // Main bunker roof, command tower and illuminated windows.
        DrawRect(new Rectangle((int)p.X - 19, (int)p.Y - 17, 38, 34), new Color(42, 59, 74));
        DrawRect(new Rectangle((int)p.X - 15, (int)p.Y - 13, 30, 26), new Color(65, 84, 99));
        DrawRect(new Rectangle((int)p.X - 10, (int)p.Y - 8, 20, 16), new Color(15, 29, 43));
        DrawRect(new Rectangle((int)p.X - 7, (int)p.Y - 5, 14, 3), faction);
        DrawRect(new Rectangle((int)p.X - 7, (int)p.Y + 2, 14, 3), new Color(111, 190, 218));
        DrawLine(p + new Vector2(0, -17), p + new Vector2(0, -31), steel, 3);
        DrawCircle(p + new Vector2(0, -33), 3, new Color(255, 83, 74));
        DrawLine(p + new Vector2(-25, 0), p + new Vector2(-35, 0), steel, 4);
        DrawLine(p + new Vector2(25, 0), p + new Vector2(35, 0), steel, 4);
        // Pulsing faction beacon.
        float pulse = .55f + .45f * (float)Math.Sin(_visualTime * 4 + p.X * .01f);
        DrawCircle(p + new Vector2(0, -40), 3, new Color(255, (byte)(100 + 120 * pulse), 70));
        if (_selected.Contains(b))
        {
            DrawRing(p, 50, Color.White, 3);
            DrawRing(p, 55, new Color(75, 190, 255, 210), 2);
        }
        // Troop strength strip.
        DrawRect(new Rectangle((int)p.X - 23, (int)p.Y + 48, 46, 6), new Color(7, 15, 25));
        DrawRect(new Rectangle((int)p.X - 22, (int)p.Y + 49,
            (int)(44 * Math.Clamp(b.Troops / 120f, .03f, 1f)), 4), faction);
        DrawNumber(p + new Vector2(-12, -7), (int)b.Troops, Color.White, 1.15f);
    }

    private void DrawArmyDot(Army army)
    {
        Color faction = Factions[Math.Clamp(army.Owner, 0, Factions.Length - 1)];
        // A compact round token with a dark rim and a bright center highlight.
        DrawCircle(army.Position, 8, new Color(5, 14, 24, 220));
        DrawCircle(army.Position, 6, faction);
        DrawCircle(army.Position + new Vector2(-1.8f, -2f), 2, new Color(245, 250, 255, 220));
    }

    private void DrawVehicle(Vector2 p, Vector2 direction, Color faction, float scale)
    {
        float angle = (float)Math.Atan2(direction.Y, direction.X);
        Vector2 forward = direction * (10 * scale);
        Vector2 side = new(-direction.Y, direction.X);
        DrawLine(p - forward + side * (5 * scale), p + forward + side * (5 * scale), new Color(5, 12, 20), Math.Max(3, (int)(7 * scale)));
        DrawLine(p - forward - side * (5 * scale), p + forward - side * (5 * scale), new Color(5, 12, 20), Math.Max(3, (int)(7 * scale)));
        DrawLine(p - forward, p + forward, faction, Math.Max(4, (int)(8 * scale)));
        DrawCircle(p + forward * .55f, Math.Max(2, (int)(3 * scale)), new Color(220, 235, 243));
        DrawCircle(p - forward * .6f, Math.Max(2, (int)(2 * scale)), new Color(255, 190, 80));
    }

    private void DrawImpact(ImpactEffect impact)
    {
        float t = Math.Clamp(impact.Age / impact.Duration, 0f, 1f);
        int radius = 8 + (int)(64 * (1f - (1f - t) * (1f - t)));
        byte alpha = (byte)(220 * (1f - t));
        Color hot = new(255, (int)(190 - 115 * t), 65, (int)alpha);
        DrawRing(impact.Position, radius, hot, 3);
        DrawRing(impact.Position, Math.Max(2, radius / 2), new Color(255, 220, 145, (int)alpha), 2);
        for (int i = 0; i < 8; i++)
        {
            float a = (float)(i * Math.PI / 4 + impact.Age * 2);
            Vector2 from = impact.Position + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (radius * .45f);
            Vector2 to = impact.Position + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (radius + 8);
            DrawLine(from, to, new Color(255, 183, 86, (int)alpha), 2);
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
        DrawPanel(new Rectangle(30, 240, 660, 800));
        DrawTextBars(new Vector2(65, 270), GameLanguage.Get("language"), Color.White, 1.15f);
        for (int i = 0; i < GameLanguage.Languages.Length; i++)
        {
            var language = GameLanguage.Languages[i];
            bool active = language.Code == GameLanguage.Current;
            DrawPanel(new Rectangle(55, 320 + i * 62, 610, 52));
            DrawTextBars(new Vector2(80, 330 + i * 62),
                (active ? "✓  " : "") + language.NativeName, active ? new Color(255, 211, 100) : Color.White, .9f);
        }
    }

    private void DrawTechTreePanel()
    {
        DrawPanel(new Rectangle(30, 240, 660, 800));
        DrawTextBars(new Vector2(65, 270), "TECHNOLOGY TREE", new Color(255, 211, 100), 1.15f);
        DrawTextBars(new Vector2(575, 270), "CLOSE X", Color.White, .72f);
        string[] names = { "ARMY POWER", "ECONOMY", "DEFENSE", "MOVEMENT SPEED" };
        string[] effects = { "+12% attack / level", "+15% production / level", "+12% defense / level", "+10% speed / level" };
        int[] levels = { _techArmy, _techEconomy, _techDefense, _techSpeed };
        for (int i = 0; i < 4; i++)
        {
            int y = 350 + i * 140;
            DrawPanel(new Rectangle(55, y, 610, 112));
            DrawTextBars(new Vector2(80, y + 15), names[i], Color.White, .95f);
            DrawTextBars(new Vector2(80, y + 53), effects[i], new Color(165, 194, 213), .72f);
            DrawTextBars(new Vector2(455, y + 18), "LEVEL " + levels[i] + "/5", new Color(255, 211, 100), .78f);
            DrawTextBars(new Vector2(455, y + 60), levels[i] >= 5 ? "MAX" : "BUY " + (50 * (levels[i] + 1)), Color.White, .78f);
        }
        DrawTextBars(new Vector2(75, 930), "Tap a technology row to research. Progress is saved.", new Color(180, 198, 213), .68f);
    }

    public void PauseGame() => _paused = true;
    public void ResumeGame() => _paused = false;

    private sealed class BaseNode
    {
        public Vector2 Position { get; }
        public int Owner { get; set; }
        public float Troops { get; set; }
        public float Production { get; set; }
        public int Level { get; set; } = 1;
        public int ProvinceIndex => Math.Clamp((int)(Position.X / 240f), 0, 2) + Math.Clamp((int)(Position.Y / 800f), 0, 1) * 3;
        public BaseNode(Vector2 position, int owner, float troops, float production)
        { Position = position; Owner = owner; Troops = troops; Production = production; }
    }

    private sealed class VisualParticle
    {
        public Vector2 Position { get; set; }
        public Vector2 Velocity { get; set; }
        public Color Color { get; }
        public float Age { get; set; }
        public float Lifetime { get; }
        public float Size { get; }
        public VisualParticle(Vector2 position, Vector2 velocity, Color color, float lifetime, float size)
        { Position = position; Velocity = velocity; Color = color; Lifetime = lifetime; Size = size; }
    }

    private sealed class ImpactEffect
    {
        public Vector2 Position { get; }
        public int Owner { get; }
        public float Age { get; set; }
        public float Duration => .55f;
        public ImpactEffect(Vector2 position, int owner) { Position = position; Owner = owner; }
    }

    private enum UnitType { Infantry, Tank, Artillery, Aircraft, Navy }

    private sealed class Army
    {
        public Vector2 Position { get; set; }
        public BaseNode Target { get; }
        public int Owner { get; }
        public int Count { get; }
        public float LaunchDelay { get; set; }
        public UnitType Type { get; }
        public float SpeedMultiplier => Type switch
        {
            UnitType.Infantry => 1.0f,
            UnitType.Tank => .82f,
            UnitType.Artillery => .68f,
            UnitType.Aircraft => 1.55f,
            UnitType.Navy => .92f,
            _ => 1f
        };
        public float AttackMultiplier => Type switch
        {
            UnitType.Infantry => 1.0f,
            UnitType.Tank => 1.45f,
            UnitType.Artillery => 1.75f,
            UnitType.Aircraft => 1.25f,
            UnitType.Navy => 1.15f,
            _ => 1f
        };
        public Army(Vector2 position, BaseNode target, int owner, int count, UnitType type, float launchDelay)
        { Position = position; Target = target; Owner = owner; Count = count; Type = type; LaunchDelay = launchDelay; }
    }
}