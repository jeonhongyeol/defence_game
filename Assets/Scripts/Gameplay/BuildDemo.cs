using AstralGuardians.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo : MonoBehaviour
    {
        private static readonly Color[] TerrainMoteColors =
        {
            new(.98f, .85f, .35f), new(.36f, .90f, .75f), new(1f, .81f, .49f),
            new(.66f, .89f, 1f), new(1f, .53f, .26f), new(.65f, .91f, 1f),
            new(.78f, .54f, 1f), new(.86f, 1f, .64f), new(.62f, .84f, 1f), new(.84f, .62f, 1f)
        };

        private static readonly Vector3[] OpeningRoute =
        {
            new(-8.65f, -.66f), new(-6.45f, -.72f), new(-5.15f, .26f), new(-3.85f, 1.78f),
            new(-1.72f, 2.30f), new(.54f, 1.88f), new(1.32f, .75f), new(.07f, -.14f),
            new(-2.17f, -.20f), new(-3.10f, -1.48f), new(-2.13f, -2.50f), new(.20f, -2.45f),
            new(2.24f, -1.94f), new(4.00f, -.83f), new(4.23f, .66f)
        };
        private static readonly Vector3 OpeningHero = new(-.72f, .89f);
        private static readonly Vector3 OpeningSecondTower = new(2.3f, .03f);

        private static readonly Vector3[][] Routes =
        {
            new Vector3[] { new(-7.55f, -.85f), new(-5.7f, -.75f), new(-4.5f, 1.35f), new(-2.45f, 2.12f),
                new(.1f, 1.9f), new(1.45f, .72f), new(.3f, -.38f), new(-2.45f, -.45f), new(-3.2f, -1.5f),
                new(-1.95f, -2.34f), new(.65f, -2.2f), new(2.95f, -1.65f), new(4.33f, -.45f), new(4.1f, .76f) },
            new Vector3[] { new(-7.55f, 1.45f), new(-5.65f, 1.65f), new(-4.7f, .05f), new(-3.4f, -1.68f),
                new(-1.1f, -2.2f), new(.58f, -1.28f), new(.15f, .1f), new(-1.15f, 1.42f), new(.7f, 2.22f),
                new(2.6f, 1.64f), new(3.12f, .04f), new(3.64f, -.86f), new(4.54f, -.69f) },
            new Vector3[] { new(-7.55f, -.95f), new(-5.4f, -1.67f), new(-3.5f, -.74f), new(-3.6f, .97f),
                new(-1.85f, 2.18f), new(.55f, 1.72f), new(1.2f, .39f), new(.34f, -.62f), new(-1.48f, -1.0f),
                new(-.65f, -2.14f), new(2.15f, -1.95f), new(3.65f, -.86f), new(4.37f, .87f) }
        };

        private static readonly TowerArchetype[] TowerTypes =
        {
            TowerArchetype.Archer, TowerArchetype.Cannon, TowerArchetype.IceMage, TowerArchetype.Wizard
        };

        private static readonly string[] TowerNames = { "궁수", "포수", "빙결술사", "마법사" };
        private static readonly string[] TowerArtwork = { "Archer", "Cannon", "Ice", "Wizard" };
        private static readonly int[] TowerCosts = { 140, 190, 165, 180 };
        private static readonly float[] TowerRanges = { 3.4f, 3.4f, 2.65f, 3.4f };
        private static readonly Color[] TowerColors =
        {
            new(.31f, .68f, .38f), new(.83f, .39f, .22f), new(.27f, .61f, .82f), new(.61f, .40f, .78f)
        };
        private static readonly Vector3[] HeroPositions = { new(-.7f, .56f), new(-1.8f, .55f), new(-.7f, .56f) };
        private static readonly Vector3[] StarterPositions = { new(-4.55f, -1.85f), new(-4.2f, 1.55f), new(-4.6f, 1.18f) };
        private static int _requestedStage = -1;
        private static bool _openedHome;
        private readonly System.Collections.Generic.List<Vector3> _landmarks = new();
        private float _sceneEnteredAt;
        private float _waveBannerUntil;
        private ScreenDialog _dialog;
        private bool _pausedBeforeDialog;
        private Vector3 _heroPosition;
        private ArmoryProfile _armory;
        private BattleSound _sound;
        private static int _requestedBoosters;
        private static int _requestedPreparation = -1;
        private bool _returnToPrep;
        private int _availableBoosters;
        private int _plannedBoosters;
        private int _clearGold;
        private int _clearGems;
        private int _clearShards;
        private float _victoryAt;
        private float _combatSeconds;
        private float _openingCountdown;
        private float RoadWidth => _stageIndex == 0 ? 1.17f : 1.02f;
        private float _nextAutoWave;
        private int[] _equippedTowers;
        private static readonly string[] HeroNames = { "레오나", "실비아", "볼트", "아르카나" };
        private static readonly string[] HeroArt = { "Leona", "Silvia", "Volt", "Arcana" };
        private static readonly string[] SkillOne = { "화염", "저격", "충격", "비전" };
        private static readonly string[] SkillTwo = { "격려", "화살비", "지원금", "정지장" };

        private enum ScreenDialog { None, Pause, ExitBattle, Restart, Quit }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            _requestedStage = -1;
            _requestedBoosters = 0;
            _requestedPreparation = -1;
            _openedHome = false;
        }

        private Camera _camera;
        private BattleArt _art;
        private SpriteRenderer _background;
        private SpriteRenderer _coreVisual;
        private Bounds _coreFootprint;
        private readonly SpriteRenderer[] _motes = new SpriteRenderer[14];
        private GameManager _game;
        private WaveSpawner _spawner;
        private PathManager _path;
        private HeroController _hero;
        private Font _font;
        private TowerController _selectedTower;
        private SpriteRenderer _placementPreview;
        private SpriteRenderer _rangePreview;
        private const float PlacementCellSize = .84f;
        private readonly System.Collections.Generic.HashSet<Vector3> _placementCells = new();
        private int _stageIndex;
        private int _chapter;
        private int _selectedStage;
        private Vector3 _starterPosition;
        private int _starsEarned;
        private int _pointerId = int.MinValue;
        private int _dragTower = -1;
        private Vector2 _pointerStart;
        private Vector2 _pointerPosition;
        private bool _startedOnDock;
        private string _notice;
        private float _noticeUntil;
        private string _bossName;
        private bool _loading;

        private void Awake()
        {
#if UNITY_ANDROID || UNITY_IOS
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
#endif
            Time.timeScale = 1f;
            _stageIndex = _requestedStage;
            _availableBoosters = _requestedBoosters;
            _requestedBoosters = 0;
            _requestedStage = -1;
            _selectedStage = _stageIndex >= 0 ? _stageIndex :
                _requestedPreparation >= 0 ? _requestedPreparation : Campaign.LastUnlocked;
            if (_requestedPreparation >= 0)
            {
                _requestedPreparation = -1;
                _worldPanel = WorldPanel.Prep;
            }
            bool firstLaunch = !_openedHome && _stageIndex < 0;
            _chapter = _selectedStage / Campaign.StagesPerChapter;
            if (firstLaunch) ShowLaunchSplash(1.25f, showCapture: false);
            _openedHome = true;
            _font = Resources.Load<Font>("CampaignSans");
            _armory = new ArmoryProfile();
            var equipped = new System.Collections.Generic.List<int>(TowerTypes.Length);
            for (int i = 0; i < TowerTypes.Length; i++)
                if (_armory.IsEquipped(i)) equipped.Add(i);
            _equippedTowers = equipped.ToArray();
            _sceneEnteredAt = Time.unscaledTime;

            _camera = new GameObject("Battle Camera").AddComponent<Camera>();
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.orthographic = true;
            _camera.gameObject.AddComponent<AudioListener>();
            _sound = gameObject.AddComponent<BattleSound>();
            _sound.Configure(_armory);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(.06f, .14f, .12f);
            _art = gameObject.AddComponent<BattleArt>();
            _art.StageIndex = _stageIndex;
            _art.Profile = _armory;
            _art.Sound = _sound;
            UpdateBackdrop();
            if (_stageIndex >= 0) SetUpBattle(Campaign.Stages[_stageIndex]);
            FrameBattlefield();
        }

        private void SetUpBattle(CampaignStage stage)
        {
            _game = gameObject.AddComponent<GameManager>();
            int goldBonus = (_availableBoosters & 1) != 0 ? 120 : 0;
            _availableBoosters &= ~1;
            _game.ConfigureStage(stage.Lives + _armory.RuneBonus(5) * 2,
                stage.Gold + goldBonus + _armory.RuneBonus(3) * 25, stage.Waves.Count);
            _game.onStageClear = new UnityEvent();
            _game.onStageClear.AddListener(() =>
            {
                _victoryAt = Time.unscaledTime;
                _starsEarned = Campaign.EarnedStars(_stageIndex, _game.CurrentLives);
                int previous = Campaign.Stars(_stageIndex);
                _clearGold = previous == 0 ? 110 : 0;
                _clearGems = Mathf.Max(0, _starsEarned - previous) * 6;
                _clearShards = previous == 0 ? ArmoryProfile.StageShardReward(_stageIndex) : 0;
                Campaign.SaveClear(_stageIndex, _game.CurrentLives);
                _armory.TrackWin(_stageIndex, _starsEarned, previous, _combatSeconds);
                _sound.SetMusic(MusicMode.World);
                _sound.Play(SoundCue.Win);
            });
            _game.onGameOver = new UnityEvent();
            _game.onGameOver.AddListener(() =>
            {
                CancelPlacement();
                _sound.SetMusic(MusicMode.World);
                _sound.Play(SoundCue.Loss);
            });

            var pool = gameObject.AddComponent<PoolManager>();
            Vector3[] route = RouteForStage(_stageIndex);
            SetUpMap(route);
            SetUpHero();

            var enemy = _art.Place("Bloom", Vector3.zero, 1f, 8).gameObject;
            enemy.SetActive(false);
            enemy.AddComponent<BloomEntity>();
            pool.CreatePool("Bloom", enemy, 32);
            var projectile = _art.Place("Glow", Vector3.zero, .4f, 18).gameObject;
            projectile.SetActive(false);
            projectile.AddComponent<ProjectileEntity>();
            pool.CreatePool("Projectile", projectile, 32);

            _spawner = gameObject.AddComponent<WaveSpawner>();
            _spawner.ConfigureStage(stage.Waves, stage.MinimumCore);
            _spawner.onWaveCompleted = new UnityEvent();
            _spawner.onWaveCompleted.AddListener(() =>
            {
                _armory.TrackWave(_spawner.CompletedWaves);
                _nextAutoWave = Time.unscaledTime + 3f;
                _sound.SetMusic(MusicMode.World);
                if (!_game.IsFinished) _game.AddGold(_armory.ResearchRank(3) * 12);
            });
            _spawner.onWaveStarted = new UnityEvent();
            _spawner.onWaveStarted.AddListener(() =>
            {
                _openingCountdown = 0f;
                _bossName = null;
                bool bossWave = _spawner.WarningBoss != BossType.None;
                _sound.SetMusic(bossWave ? MusicMode.Boss : MusicMode.Battle);
                _sound.Play(bossWave ? SoundCue.Alert : SoundCue.Wave);
                _waveBannerUntil = Time.unscaledTime + 1.25f;
                _art.Impact(route[0] + Vector3.right * .5f, new Color(.50f, .84f, 1f), .65f);
            });
            _spawner.onBossSpawned = new UnityEvent<BossType>();
            _spawner.onBossSpawned.AddListener(boss => _bossName = BossBloomBehaviour.DisplayName(boss));

            var starter = _stageIndex < 3 ? 0 : 3;
            PlaceTower(_starterPosition, _armory.IsEquipped(starter) ? starter : _equippedTowers[0]);
            if (_stageIndex == 0)
            {
                _openingCountdown = 3.5f;
                int second = _armory.IsEquipped(2) ? 2 : _equippedTowers[_equippedTowers.Length - 1];
                PlaceTower(OpeningSecondTower, second);
                ShowNotice("타워를 길 옆 잔디로 끌어 놓으세요.");
                _noticeUntil = Time.unscaledTime + 5f;
            }
            _placementPreview = _art.Place("Archer", Vector3.zero, .85f, 26);
            _placementPreview.enabled = false;
            _rangePreview = _art.Place("Ring", Vector3.zero, 1f, -1);
            _rangePreview.enabled = false;
        }

        private static Vector3[] RouteForStage(int index)
        {
            if (index == 0) return OpeningRoute;
            if (index < 9)
                return System.Array.ConvertAll(Routes[index / 3], point => StagePoint(point, index % 3));

            var route = new Vector3[10];
            int region = index / Campaign.StagesPerChapter;
            float phase = index * 2.399963f;
            for (int i = 0; i < route.Length; i++)
            {
                float t = i / (float)(route.Length - 1);
                float y = Mathf.Sin(t * Mathf.PI * (2f + (index % 4) * .7f) + phase) * (1.25f + (index % 5) * .17f);
                y += Mathf.Sin(t * 12f - phase * .5f) * (.34f + region * .024f);
                route[i] = new Vector3(Mathf.Lerp(-7.55f, 4.25f, t), y);
            }
            return route;
        }

        private static Vector3 StagePoint(Vector3 point, int step)
        {
            if (step == 1) point.y = -point.y;
            if (step == 2)
            {
                point.y = point.y * .88f + .14f * Mathf.Sin(point.x * .5f);
                point.x += .18f * Mathf.Sin(point.y);
            }
            return point;
        }

        private void UpdateBackdrop()
        {
            string backdrop = _stageIndex >= 0 ? Campaign.Backdrop(_stageIndex) : Campaign.WorldMap(_chapter);
            if (_background == null) _background = _art.Place(backdrop, Vector3.zero, 1f, -40);
            else _background.sprite = _art.Sprite(backdrop);
        }

        private void SetUpMap(Vector3[] route)
        {
            _path = new GameObject("Enemy Path").AddComponent<PathManager>();
            var points = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                points[i] = new GameObject($"Waypoint {i}").transform;
                points[i].SetParent(_path.transform);
                points[i].position = route[i];
            }
            _path.SetWaypoints(points);
            if (_stageIndex < 9)
            {
                _heroPosition = _stageIndex == 0 ? OpeningHero : StagePoint(HeroPositions[_stageIndex / 3], _stageIndex % 3);
                _starterPosition = StagePoint(StarterPositions[_stageIndex / 3], _stageIndex % 3);
            }
            else
            {
                _heroPosition = FindOpenGround(-.9f, Vector3.positiveInfinity);
                _starterPosition = FindOpenGround(-4.5f, _heroPosition);
            }
            string terrain = $"Terrain/{Campaign.BattleRegion(_chapter)}";
            BattleRoad.Create(_art, _path, RoadWidth, _chapter == 0 ? "CobbleSurface" : terrain + "Road");
            Vector3 core = route[^1];
            SpriteRenderer baseplate = _art.Place(_chapter == 0 ? "FieldCoreBase" : terrain + "Base",
                core + Vector3.down * .14f, 2.05f, -13);
            baseplate.transform.localScale = new Vector3(2.05f, 1.65f, 1f);
            _coreFootprint = baseplate.bounds;
            _art.Shadow(core + Vector3.down * .33f, 1.6f);
            _art.Place("Glow", core, 2.3f, -11).color = new Color(.25f, .85f, 1f, .72f);
            _coreVisual = _art.Place("Core", core + Vector3.up * .08f, 1.45f, 4);
            for (int i = 0; i < _motes.Length; i++)
                _motes[i] = _art.Place(_chapter == 5 ? "Ring" : "Glow", Vector3.zero, .12f, 0);

            string landmark = _chapter == 0 ? "FieldRune" : terrain + "Rune";
            int step = _stageIndex % Campaign.StagesPerChapter;
            var scenery = new Vector3[] { new(-6.25f, 1.7f), new(-4.95f, -2.72f), new(3.8f, 2.45f),
                new(2.7f, -2.86f) };
            for (int i = 0; i < scenery.Length; i++)
            {
                float shift = Mathf.Sin((_stageIndex + 1) * (i + 1) * 1.71f);
                Vector3 position = scenery[i] + new Vector3(shift * .55f, shift * .23f);
                if (_path.OverlapsPath(position, .9f) || (position - _heroPosition).sqrMagnitude < 1.5f ||
                    (position - _starterPosition).sqrMagnitude < 1.2f || (position - core).sqrMagnitude < 1.7f ||
                    (_stageIndex == 0 && (position - OpeningSecondTower).sqrMagnitude < 1.2f)) continue;
                _landmarks.Add(position);
                _art.Shadow(position + Vector3.down * .26f, .87f);
                _art.Place(landmark, position, .88f + .04f * step, 3).flipX = i % 2 != 0;
            }

            for (int row = -3; row <= 3; row++)
                for (int column = -8; column <= 5; column++)
                {
                    Vector3 position = new(column * PlacementCellSize, row * PlacementCellSize);
                    if (CanPlaceOnGround(position)) _placementCells.Add(position);
                }
        }

        private Vector3 FindOpenGround(float x, Vector3 occupied)
        {
            for (int radius = 0; radius <= 6; radius++)
                for (int i = 0; i < 10; i++)
                {
                    float y = (i % 2 == 0 ? 1f : -1f) * (.9f + i / 2 * .46f);
                    Vector3 position = new(x + radius * .2f, y);
                    if (!_path.OverlapsPath(position, .85f) && (position - occupied).sqrMagnitude > 1.2f)
                        return position;
                }
            return new Vector3(x, -2.9f);
        }

        private int HeroBaseDamage(int hero) =>
            1 + _armory.HeroRank(hero) + _armory.Weapon + _armory.RuneBonus(4) + _armory.RuneSetBonus;
        private static float HeroAttackRange(HeroId hero) => hero == HeroId.Silvia ? 7.5f : 3.5f;

        private void SetUpHero()
        {
            Vector3 position = _heroPosition;
            var actor = new GameObject("Battle Hero");
            actor.transform.SetParent(_art.transform);
            actor.transform.position = position;
            var renderer = _art.Place(CurrentHeroArt(), position, 1.51f, 13, actor.transform);
            _art.Shadow(position + Vector3.down * .43f, 1.05f, actor.transform);
            _hero = actor.AddComponent<HeroController>();
            _hero.heroId = _armory.SelectedHero;
            _hero.attackRange = HeroAttackRange(_hero.heroId);
            _hero.currentLevel = _armory.HeroRank((int)_hero.heroId);
            _hero.baseDamage = HeroBaseDamage((int)_hero.heroId);
            _hero.skill1Cooldown = 14f;
            _hero.skill2Cooldown = 24f;
            _hero.skill2UnlockLevel = 3;
            _hero.xpToNextLevel = 20f * Mathf.Pow(1.25f, _hero.currentLevel - 1);
            actor.AddComponent<ActorMotion>().Configure(renderer);
            _hero.onHeroLevelUp = new UnityEvent<int>();
            _hero.onHeroLevelUp.AddListener(level =>
            {
                if (level < 3) return;
                if (_hero.heroId == HeroId.Leona && _armory.Skin == 0) renderer.sprite = _art.Sprite("LeonaElite");
                _art.Impact(position, new Color(1f, .73f, .31f), .68f);
            });
        }

        private void Update()
        {
            FrameBattlefield();
            AnimateScenery();
            _sound.SetPaused(_game != null && _game.IsPaused);
            if (_loading) return;
            if (Input.GetKeyDown(KeyCode.F12)) RequestCapture();
            if (LaunchSplashVisible || PollNicknameKeyboard()) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_nicknameDraft != null) EndNicknameEdit();
                else if (_dialog != ScreenDialog.None) CloseDialog();
                else if (_stageIndex >= 0 && !_game.IsFinished) OpenDialog(ScreenDialog.Pause);
                else if (_stageIndex >= 0) OpenStage(-1);
                else if (_worldPanel != WorldPanel.None)
                {
                    if (_worldPanel == WorldPanel.Profile) EndNicknameEdit();
                    _worldPanel = _returnToPrep ? WorldPanel.Prep : WorldPanel.None;
                    _returnToPrep = false;
                }
                else OpenDialog(ScreenDialog.Quit);
            }
            if (_stageIndex < 0 || _loading || _dialog != ScreenDialog.None) return;
            if (_game.IsFinished || _game.IsPaused || _spawner.WarningBoss != BossType.None)
            {
                CancelPlacement();
                return;
            }

            if (_openingCountdown > 0f)
            {
                _openingCountdown -= Time.unscaledDeltaTime;
                if (_openingCountdown <= 0f && _spawner.CompletedWaves == 0 && !_spawner.IsSpawning)
                    _spawner.StartNextWave();
            }
            if (_spawner.IsSpawning) _combatSeconds += Time.deltaTime;
            if (_armory.AutoWave && !_spawner.IsSpawning && _spawner.CompletedWaves > 0 &&
                Time.unscaledTime >= _nextAutoWave)
                _spawner.StartNextWave();
            ReadPlacementPointer();
            UpdatePlacementPreview();
        }

        private void AnimateScenery()
        {
            if (_coreVisual == null) return;
            float t = Time.time;
            _coreVisual.transform.localScale = Vector3.one * (1.45f + .025f * Mathf.Sin(t * 2.2f));
            Color light = TerrainMoteColors[_chapter];
            float opacity = _chapter == 5 ? .55f : .8f;
            for (int i = 0; i < _motes.Length; i++)
            {
                float cycle = Mathf.Repeat(t * (.10f + (i % 3) * .018f) + i * .618f, 1f);
                float x = -6.9f + (i * 1.79f) % 11.5f + Mathf.Sin(cycle * 6.28f + i) * .55f;
                float y = -2.8f + (i * .83f) % 5.5f + cycle * .63f;
                if (_chapter == 5)
                {
                    y = Mathf.Repeat(y + t * (.12f + i % 3 * .035f) + 3.65f, 7.3f) - 3.65f;
                    _motes[i].transform.localScale = Vector3.one * (.17f + i % 4 * .048f);
                }
                _motes[i].enabled = !_armory.LowEffects || i < 5;
                _motes[i].transform.position = new Vector3(x, y);
                light.a = Mathf.Sin(cycle * Mathf.PI) * opacity;
                _motes[i].color = light;
            }
        }

        private void FrameBattlefield()
        {
            _camera.orthographicSize = Mathf.Max(3.8f, 7.75f / Mathf.Max(.1f, _camera.aspect));
            float height = _camera.orthographicSize * 2f;
            float width = height * _camera.aspect;
            float fit = Mathf.Max(height, width / _background.sprite.bounds.size.x);
            _background.transform.localScale = Vector3.one * fit;
        }

        private void ReadPlacementPointer()
        {
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began && _pointerId == int.MinValue)
                        BeginPointer(touch.fingerId, touch.position);
                    if (_pointerId != touch.fingerId) continue;

                    _pointerPosition = touch.position;
                    if (touch.phase == TouchPhase.Ended) ReleasePointer(touch.position);
                    else if (touch.phase == TouchPhase.Canceled) CancelPlacement();
                }
                return;
            }

            if (_pointerId >= 0) CancelPlacement();
            if (Input.GetMouseButtonDown(0)) BeginPointer(-1, Input.mousePosition);
            if (_pointerId != -1) return;
            _pointerPosition = Input.mousePosition;
            if (Input.GetMouseButtonUp(0)) ReleasePointer(_pointerPosition);
        }

        private int DockTowerAt(BattleLayout layout, Vector2 hud)
        {
            int slot = layout.TowerAt(hud);
            return slot >= 0 && slot < _equippedTowers.Length ? _equippedTowers[slot] : -1;
        }

        private void BeginPointer(int id, Vector2 screen)
        {
            var layout = new BattleLayout(Screen.safeArea);
            Vector2 hud = layout.ToHud(screen);
            int dockTower = DockTowerAt(layout, hud);
            if (dockTower >= 0)
            {
                if (_game.CurrentGold < TowerCosts[dockTower])
                {
                    CancelPlacement();
                    _selectedTower = null;
                    ShowNotice("골드가 부족합니다.");
                    return;
                }
                _startedOnDock = true;
                _dragTower = dockTower;
                _selectedTower = null;
            }
            else
            {
                if (BlocksPlacement(layout, hud)) return;
                _startedOnDock = false;
            }

            _pointerId = id;
            _noticeUntil = 0f;
            _pointerStart = screen;
            _pointerPosition = screen;
        }

        private void ReleasePointer(Vector2 screen)
        {
            var layout = new BattleLayout(Screen.safeArea);
            Vector2 hud = layout.ToHud(screen);
            float move = (screen - _pointerStart).magnitude / layout.Scale;
            int tower = _dragTower;
            _pointerId = int.MinValue;
            if (_startedOnDock && move < 10f && DockTowerAt(layout, hud) == tower) return;

            if (BlocksPlacement(layout, hud))
            {
                CancelPlacement();
                return;
            }

            Vector3 world = WorldPoint(screen);
            if (tower >= 0)
            {
                world = SnapToPlacementCell(world);
                bool valid = CanUsePlacementCell(layout, world);
                if (valid && _game.TrySpendGold(TowerCosts[tower]))
                {
                    PlaceTower(world, tower);
                    _art.Impact(world, new Color(.38f, .96f, .67f), .52f);
                }
                else ShowNotice(valid ? "골드가 부족합니다." : "초록색으로 표시된 칸에 타워를 놓으세요.");
            }
            else if (move < 12f)
            {
                _selectedTower = null;
                _showUpgradePaths = false;
                float nearest = .72f * .72f;
                foreach (var candidate in TowerController.ActiveTowers)
                {
                    float distance = (candidate.transform.position - world).sqrMagnitude;
                    if (distance > nearest) continue;
                    nearest = distance;
                    _selectedTower = candidate;
                }
            }

            CancelPlacement();
        }

        private void UpdatePlacementPreview()
        {
            var layout = new BattleLayout(Screen.safeArea);
            Vector2 hud = layout.ToHud(_pointerPosition);
            bool show = _dragTower >= 0 && _pointerId != int.MinValue &&
                !BlocksPlacement(layout, hud);
            _placementPreview.enabled = show;
            _rangePreview.enabled = show || _selectedTower != null;
            if (show)
            {
                Vector3 position = SnapToPlacementCell(WorldPoint(_pointerPosition));
                bool valid = CanUsePlacementCell(layout, position) &&
                    _game.CurrentGold >= TowerCosts[_dragTower];
                _placementPreview.sprite = _art.Sprite(ArmoryTowerArt(_dragTower));
                _placementPreview.transform.position = position;
                _placementPreview.color = valid ? new Color(.64f, 1f, .8f, .86f) : new Color(1f, .42f, .33f, .78f);
                SetRange(position, EffectiveRange(_dragTower), _placementPreview.color);
            }
            else if (_selectedTower != null)
                SetRange(_selectedTower.transform.position, _selectedTower.attackRange, new Color(.56f, .95f, 1f, .72f));
        }

        private void SetRange(Vector3 position, float range, Color color)
        {
            _rangePreview.transform.position = position;
            _rangePreview.transform.localScale = Vector3.one * (range * 2.5f);
            _rangePreview.color = color;
        }

        private Vector3 WorldPoint(Vector2 screen)
        {
            Vector3 point = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
            point.z = 0f;
            return point;
        }

        private static Vector3 SnapToPlacementCell(Vector3 position) => new(
            Mathf.Round(position.x / PlacementCellSize) * PlacementCellSize,
            Mathf.Round(position.y / PlacementCellSize) * PlacementCellSize);

        private bool BlocksPlacement(BattleLayout layout, Vector2 hud) =>
            layout.BlocksField(hud) || WorkshopRect(layout).Contains(hud);

        private bool CanUsePlacementCell(BattleLayout layout, Vector3 position)
        {
            if (!_placementCells.Contains(position) || !IsPlacementCellVisible(layout, position)) return false;
            foreach (var tower in TowerController.ActiveTowers)
                if ((position - tower.transform.position).sqrMagnitude < .77f * .77f) return false;
            return true;
        }

        private Rect PlacementCellRect(BattleLayout layout, Vector3 position)
        {
            Vector2 center = layout.ToHud(_camera.WorldToScreenPoint(position));
            float size = .65f * _camera.pixelHeight / (2f * _camera.orthographicSize * layout.Scale);
            return new Rect(center.x - size * .5f, center.y - size * .5f, size, size);
        }

        private bool IsPlacementCellVisible(BattleLayout layout, Vector3 position)
        {
            Rect cell = PlacementCellRect(layout, position);
            return !BlocksPlacement(layout, cell.min) && !BlocksPlacement(layout, cell.max) &&
                !BlocksPlacement(layout, new Vector2(cell.xMin, cell.yMax)) &&
                !BlocksPlacement(layout, new Vector2(cell.xMax, cell.yMin));
        }

        private bool CanPlaceOnGround(Vector3 position)
        {
            if (position.x < -6.95f || position.x > 4.8f || Mathf.Abs(position.y) > 2.96f) return false;
            if (_path.OverlapsPath(position, RoadWidth * .5f + .34f) || (position - _heroPosition).sqrMagnitude < .85f * .85f) return false;
            Vector3 coreOffset = position - _coreFootprint.center;
            Vector3 coreRadius = _coreFootprint.extents;
            var coreClearance = new Vector2(coreOffset.x / (coreRadius.x + .2f), coreOffset.y / (coreRadius.y + .2f));
            if (coreClearance.sqrMagnitude < 1f) return false;
            foreach (Vector3 landmark in _landmarks)
                if ((position - landmark).sqrMagnitude < .78f * .78f) return false;
            return true;
        }

        private void CancelPlacement()
        {
            _pointerId = int.MinValue;
            _dragTower = -1;
            if (_placementPreview != null) _placementPreview.enabled = false;
            if (_rangePreview != null) _rangePreview.enabled = false;
        }

        private void ShowNotice(string notice)
        {
            _notice = notice;
            _noticeUntil = Time.unscaledTime + 2.2f;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                CancelPlacement();
                _armory?.Flush();
            }
        }

        private void OnDestroy()
        {
            EndNicknameEdit();
            Time.timeScale = 1f;
            if (_stageIndex >= 0) _armory?.Flush();
            foreach (Texture2D map in _routePreviews.Values) Destroy(map);
        }

        private void OpenDialog(ScreenDialog dialog)
        {
            if (_dialog == ScreenDialog.None && _game != null && !_game.IsFinished)
            {
                _pausedBeforeDialog = _game.IsPaused;
                _game.SetPaused(true);
                CancelPlacement();
            }
            _dialog = dialog;
        }

        private void CloseDialog()
        {
            _dialog = ScreenDialog.None;
            if (_game != null && !_game.IsFinished) _game.SetPaused(_pausedBeforeDialog);
        }

        private void OpenStage(int index)
        {
            if (_loading) return;
            _loading = true;
            _requestedStage = index;
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void PlaceTower(Vector3 position, int type)
        {
            var actor = _art.Place(ArmoryTowerArt(type), position, 1.27f, 12);
            _art.Shadow(position + Vector3.down * .35f, .9f, actor.transform);
            actor.gameObject.SetActive(false);
            var tower = actor.gameObject.AddComponent<TowerController>();
            tower.archetype = TowerTypes[type];
            tower.baseCost = TowerCosts[type];
            tower.canDetectCamo = tower.archetype == TowerArchetype.Wizard;
            tower.damage = TowerDamage(type);
            tower.fireInterval = tower.archetype == TowerArchetype.Cannon ? 1.25f : .76f;
            tower.attackRange = EffectiveRange(type);
            tower.fireInterval *= 1f - _armory.RuneBonus(2) * .04f;
            if (type == 1) tower.splashRadius *= 1f + _armory.ResearchRank(1) * .12f;
            tower.nextUpgradeCosts = new[] { 115, 100, 105 };
            actor.gameObject.AddComponent<ActorMotion>().Configure(actor);
            actor.gameObject.SetActive(true);
        }
    }
}
