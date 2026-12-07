using AstralGuardians.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace AstralGuardians.Gameplay
{
    public sealed class BuildDemo : MonoBehaviour
    {
        private static readonly Vector3[][] Routes =
        {
            new Vector3[] { new(-5.4f, 0f), new(5.4f, 0f) },
            new Vector3[] { new(-5.4f, -.3f), new(-2.8f, 1.05f), new(.5f, -.9f), new(5.4f, .3f) },
            new Vector3[] { new(-5.4f, .45f), new(-2.7f, -.85f), new(.1f, .9f), new(2.8f, -.8f), new(5.4f, .4f) }
        };

        private static readonly TowerArchetype[] TowerTypes =
        {
            TowerArchetype.Archer, TowerArchetype.Cannon, TowerArchetype.Wizard, TowerArchetype.IceMage
        };
        private static readonly string[] TowerNames = { "궁수", "포수", "마법사", "빙결사" };
        private static readonly int[] TowerCosts = { 140, 190, 180, 165 };
        private static readonly Color[] TowerColors =
        {
            new(.38f, .82f, .53f), new(1f, .63f, .30f), new(.78f, .57f, 1f), new(.39f, .86f, 1f)
        };

        private static int _requestedStage = -1;

        private readonly TowerController[] _towers = new TowerController[6];
        private readonly Vector3[] _slots = new Vector3[6];
        private Camera _camera;
        private GameManager _game;
        private WaveSpawner _spawner;
        private Sprite _sprite;
        private Font _font;
        private GUIStyle _heading;
        private GUIStyle _body;
        private GUIStyle _button;
        private GUIStyle _slotButton;
        private int _stageIndex;
        private int _chapter;
        private int _selectedSlot;
        private int _starsEarned;
        private string _bossName;
        private bool _loading;

        private void Awake()
        {
            Time.timeScale = 1f;
            _stageIndex = _requestedStage;
            _requestedStage = -1;
            _chapter = (_stageIndex >= 0 ? _stageIndex : Campaign.LastUnlocked) / Campaign.StagesPerChapter;
            _font = Resources.Load<Font>("CampaignSans");

            _camera = new GameObject("Battle Camera").AddComponent<Camera>();
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = _chapter switch
            {
                0 => new Color(.08f, .14f, .15f),
                1 => new Color(.11f, .12f, .23f),
                _ => new Color(.17f, .11f, .23f)
            };

            if (_stageIndex >= 0) SetUpBattle(Campaign.Stages[_stageIndex]);
        }

        private void SetUpBattle(CampaignStage stage)
        {
            _sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                new Vector2(.5f, .5f), 1f);

            _game = gameObject.AddComponent<GameManager>();
            _game.ConfigureStage(stage.Lives, stage.Gold, stage.Waves.Count);
            _game.onStageClear = new UnityEvent();
            _game.onStageClear.AddListener(() =>
            {
                _starsEarned = Campaign.EarnedStars(_stageIndex, _game.CurrentLives);
                Campaign.SaveClear(_stageIndex, _game.CurrentLives);
            });

            var pool = gameObject.AddComponent<PoolManager>();
            SetUpMap(new GameObject("Enemy Path").AddComponent<PathManager>(), Routes[_chapter]);

            var enemy = MakeMarker("Bloom Template", Vector3.zero, Vector2.one * .34f, Color.red, 1);
            enemy.SetActive(false);
            enemy.AddComponent<BloomEntity>();
            pool.CreatePool("Bloom", enemy, 32);
            var projectile = MakeMarker("Projectile Template", Vector3.zero, Vector2.one * .12f, Color.yellow, 2);
            projectile.SetActive(false);
            projectile.AddComponent<ProjectileEntity>();
            pool.CreatePool("Projectile", projectile, 32);

            _spawner = gameObject.AddComponent<WaveSpawner>();
            _spawner.ConfigureStage(stage.Waves);
            _spawner.onWaveStarted = new UnityEvent();
            _spawner.onWaveStarted.AddListener(() => _bossName = null);
            _spawner.onBossSpawned = new UnityEvent<BossType>();
            _spawner.onBossSpawned.AddListener(boss => _bossName = boss switch
            {
                BossType.Ironos => "아이어노스",
                BossType.Vortex => "볼텍스",
                _ => "글라키에스"
            });

            // 정찰 구간에는 시작부터 은신 적을 탐지할 수 있는 타워를 배치합니다.
            int starter = _chapter == 0 ? 0 : 2;
            PlaceTower(0, starter);
            _selectedSlot = 1;
        }

        private void SetUpMap(PathManager path, Vector3[] route)
        {
            var points = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                points[i] = new GameObject($"Waypoint {i}").transform;
                points[i].SetParent(path.transform);
                points[i].position = route[i];
            }
            path.SetWaypoints(points);

            Vector3 previous = route[0];
            const int segmentCount = 36;
            for (int i = 1; i <= segmentCount; i++)
            {
                Vector3 next = path.GetPointAtDistance(path.TotalPathLength * i / segmentCount);
                Vector3 delta = next - previous;
                var lane = MakeMarker("Lane", (previous + next) * .5f,
                    new Vector2(delta.magnitude + .06f, .42f), new Color(.25f, .32f, .42f), -2);
                lane.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                previous = next;
            }
            MakeMarker("Core", route[^1], new Vector2(.44f, .88f), Color.cyan, 0);

            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = path.GetPointAtDistance(path.TotalPathLength * (i + 1) / (_slots.Length + 1));
                _slots[i].y += i % 2 == 0 ? 1.05f : -1.05f;
                MakeMarker($"Pad {i + 1}", _slots[i], Vector2.one * .73f, new Color(.34f, .41f, .53f), -1);
            }
        }

        private void Update()
        {
            _camera.orthographicSize = Mathf.Max(4.6f, 6.4f / _camera.aspect);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_sprite != null) Destroy(_sprite);
        }

        private void OnGUI()
        {
            if (_loading) return;
            if (_heading == null) CreateStyles();

            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 390f, safe.height / 468f);
            if (scale <= 0f) return;
            Vector2 origin = new(safe.xMin, Screen.height - safe.yMax);
            Vector2 size = safe.size / scale;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));

            float width = Mathf.Min(size.x - 20f, 520f);
            float left = (size.x - width) * .5f;
            if (_stageIndex < 0)
                DrawStageSelect(left, (size.y - 434f) * .5f, width);
            else if (_game.IsFinished)
                DrawResult(left, (size.y - 246f) * .5f, width);
            else
                DrawBattle(left, width, size.y, origin, scale);

            GUI.matrix = previousMatrix;
        }

        private void DrawStageSelect(float left, float top, float width)
        {
            GUI.Box(new Rect(left, top, width, 434f), GUIContent.none);
            float x = left + 12f;
            float inner = width - 24f;
            GUI.Label(new Rect(x, top + 12f, inner, 40f), "아스트랄 가디언즈", _heading);

            float tabWidth = (inner - 8f) / Campaign.Chapters.Length;
            for (int chapter = 0; chapter < Campaign.Chapters.Length; chapter++)
            {
                GUI.enabled = chapter != _chapter;
                if (GUI.Button(new Rect(x + (tabWidth + 4f) * chapter, top + 57f, tabWidth, 40f),
                    Campaign.Chapters[chapter], _button))
                    _chapter = chapter;
            }

            int unlocked = Campaign.LastUnlocked;
            for (int i = 0; i < Campaign.StagesPerChapter; i++)
            {
                int index = _chapter * Campaign.StagesPerChapter + i;
                CampaignStage stage = Campaign.Stages[index];
                int stars = Campaign.Stars(index);
                string progress = index > unlocked ? "잠김" : stars > 0 ? $"별 {stars}/3" : "도전";
                float y = top + 106f + i * 104f;

                GUI.enabled = index <= unlocked;
                if (GUI.Button(new Rect(x, y, inner, 38f),
                    $"{index + 1}. {stage.Title}   ·   {stage.Waves.Count} 웨이브   ·   {progress}", _button))
                    OpenStage(index);
                GUI.enabled = true;
                GUI.Label(new Rect(x + 5f, y + 41f, inner - 10f, 58f), stage.Briefing, _body);
            }
        }

        private void DrawBattle(float left, float width, float height, Vector2 origin, float scale)
        {
            float x = left + 10f;
            float inner = width - 20f;
            GUI.Box(new Rect(left, 8f, width, 126f), GUIContent.none);
            GUI.Label(new Rect(x, 12f, inner, 30f), $"{_stageIndex + 1}. {Campaign.Stages[_stageIndex].Title}", _heading);
            int wave = _spawner.IsSpawning ? _game.CurrentWave : _spawner.CompletedWaves;
            GUI.Label(new Rect(x, 45f, inner, 22f),
                $"웨이브 {wave}/{_game.TotalWaves}   코어 {_game.CurrentLives}   골드 {_game.CurrentGold}", _body);

            GUI.enabled = !_spawner.IsSpawning && !_game.IsPaused;
            if (GUI.Button(new Rect(x, 77f, 112f, 44f), _spawner.IsSpawning ? "전투 중" : "웨이브 시작", _button))
                _spawner.StartNextWave();
            GUI.enabled = !_game.IsPaused;
            if (GUI.Button(new Rect(x + 118f, 77f, 47f, 44f), _game.IsFastForward ? "2×" : "1×", _button))
                _game.ToggleFastForward();
            GUI.enabled = true;
            if (GUI.Button(new Rect(x + 171f, 77f, 83f, 44f), _game.IsPaused ? "계속" : "일시정지", _button))
                _game.SetPaused(!_game.IsPaused);
            if (GUI.Button(new Rect(x + inner - 68f, 77f, 68f, 44f), "작전실", _button))
                OpenStage(-1);

            if (_spawner.IsSpawning)
            {
                string message = _bossName == null ? "코어에 도달하기 전에 적을 막으세요." : $"{_bossName} 출현 · 코어 도달 시 패배";
                GUI.Box(new Rect(left, height - 54f, width, 44f), GUIContent.none);
                GUI.Label(new Rect(x, height - 47f, inner, 32f), message, _body);
                return;
            }

            GUI.enabled = !_game.IsPaused;
            for (int i = 0; i < _slots.Length; i++)
            {
                Vector3 screen = _camera.WorldToScreenPoint(_slots[i]);
                float sx = (screen.x - origin.x) / scale;
                float sy = (Screen.height - screen.y - origin.y) / scale;
                GUI.backgroundColor = i == _selectedSlot ? Color.cyan : Color.white;
                if (GUI.Button(new Rect(sx - 17f, sy - 17f, 34f, 34f), (i + 1).ToString(), _slotButton))
                    _selectedSlot = i;
            }
            GUI.backgroundColor = Color.white;
            DrawWorkshop(left, width, height);
            GUI.enabled = true;
        }

        private void DrawWorkshop(float left, float width, float height)
        {
            float x = left + 10f;
            float inner = width - 20f;
            float top = height - 107f;
            GUI.Box(new Rect(left, top, width, 99f), GUIContent.none);
            TowerController tower = _towers[_selectedSlot];
            if (tower == null)
            {
                GUI.Label(new Rect(x, top + 8f, inner, 25f), $"{_selectedSlot + 1}번 자리 · 타워 설치", _body);
                float buttonWidth = (inner - 12f) / TowerTypes.Length;
                for (int i = 0; i < TowerTypes.Length; i++)
                {
                    GUI.enabled = !_game.IsPaused && _game.CurrentGold >= TowerCosts[i];
                    if (GUI.Button(new Rect(x + (buttonWidth + 4f) * i, top + 38f, buttonWidth, 46f),
                        $"{TowerNames[i]} {TowerCosts[i]}", _button) && _game.TrySpendGold(TowerCosts[i]))
                        PlaceTower(_selectedSlot, i);
                }
                return;
            }

            string towerName = TowerNames[System.Array.IndexOf(TowerTypes, tower.archetype)];
            GUI.Label(new Rect(x, top + 8f, inner, 25f),
                $"{_selectedSlot + 1}번 {towerName} · 피해 {tower.damage} · 공격 간격 {tower.fireInterval:0.00}초", _body);
            float upgradeWidth = (inner - 12f) / 4f;
            for (int path = 0; path < 3; path++)
            {
                int cost = tower.nextUpgradeCosts[path];
                string stat = path == 0 ? "화력" : path == 1 ? "연사" : "사거리";
                bool locked = tower.IsPathLocked(path);
                GUI.enabled = !_game.IsPaused && !locked && _game.CurrentGold >= cost;
                if (GUI.Button(new Rect(x + (upgradeWidth + 4f) * path, top + 38f, upgradeWidth, 46f),
                    locked ? $"{stat} 잠김" : $"{stat} {cost}", _button))
                    tower.TryUpgradePath(path);
            }
            GUI.enabled = !_game.IsPaused;
            if (GUI.Button(new Rect(x + (upgradeWidth + 4f) * 3, top + 38f, upgradeWidth, 46f),
                $"판매 {tower.GetSellRefund()}", _button))
            {
                tower.SellTower();
                _towers[_selectedSlot] = null;
            }
        }

        private void DrawResult(float left, float top, float width)
        {
            bool cleared = _game.IsStageClear;
            bool hasNext = cleared && _stageIndex + 1 < Campaign.Stages.Length;
            GUI.Box(new Rect(left, top, width, 246f), GUIContent.none);
            float x = left + 14f;
            float inner = width - 28f;
            string title = !cleared ? "방어선 붕괴" : hasNext ? "스테이지 클리어" : "캠페인 완료";
            GUI.Label(new Rect(x, top + 12f, inner, 36f), title, _heading);
            string result = cleared ? $"별 {_starsEarned}/3   ·   코어 {_game.CurrentLives}/{Campaign.Stages[_stageIndex].Lives}"
                : $"완료한 웨이브 {_spawner.CompletedWaves}/{_game.TotalWaves}";
            GUI.Label(new Rect(x, top + 55f, inner, 24f), result, _body);
            string story = cleared ? Campaign.Stages[_stageIndex].Debrief : "코어가 무너졌습니다. 다시 도전해 타워 배치와 강화 순서를 바꿔 보세요.";
            GUI.Label(new Rect(x, top + 86f, inner, 80f), story, _body);

            float buttonWidth = (inner - 8f) / 2f;
            if (GUI.Button(new Rect(x, top + 184f, buttonWidth, 44f), "작전실", _button))
                OpenStage(-1);
            if (GUI.Button(new Rect(x + buttonWidth + 8f, top + 184f, buttonWidth, 44f),
                hasNext ? "다음 스테이지" : "다시 도전", _button))
                OpenStage(hasNext ? _stageIndex + 1 : _stageIndex);
        }

        private void OpenStage(int index)
        {
            if (_loading) return;
            _loading = true;
            _requestedStage = index;
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void PlaceTower(int slot, int type)
        {
            var marker = MakeMarker(TowerNames[type], _slots[slot], Vector2.one * .57f, TowerColors[type], 0);
            marker.SetActive(false);
            var tower = marker.AddComponent<TowerController>();
            tower.archetype = TowerTypes[type];
            tower.baseCost = TowerCosts[type];
            tower.canDetectCamo = tower.archetype == TowerArchetype.Wizard;
            tower.damage = tower.archetype == TowerArchetype.Cannon ? 5 : 3;
            tower.fireInterval = tower.archetype == TowerArchetype.Cannon ? 1.25f : .76f;
            tower.attackRange = tower.archetype == TowerArchetype.IceMage ? 2.65f : 3.4f;
            tower.nextUpgradeCosts = new[] { 115, 100, 105 };
            marker.SetActive(true);
            _towers[slot] = tower;
        }

        private GameObject MakeMarker(string label, Vector3 position, Vector2 size, Color color, int order)
        {
            var marker = new GameObject(label);
            marker.transform.position = position;
            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = _sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            renderer.color = color;
            renderer.sortingOrder = order;
            return marker;
        }

        private void CreateStyles()
        {
            _heading = new GUIStyle(GUI.skin.label) { font = _font, fontSize = 23 };
            _body = new GUIStyle(GUI.skin.label) { font = _font, fontSize = 14, wordWrap = true };
            _button = new GUIStyle(GUI.skin.button) { font = _font, fontSize = 13 };
            _slotButton = new GUIStyle(_button) { fontSize = 15 };
        }
    }
}
