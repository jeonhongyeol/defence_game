using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly Color Ink = new(.055f, .116f, .112f, .95f);
        private static readonly Color Rim = new(.65f, .78f, .61f, .88f);
        private static readonly Color Cream = new(1f, .94f, .77f);
        private static readonly Color Gold = new(1f, .81f, .36f);
        private static readonly Color Green = new(.21f, .43f, .32f);

        private GUIStyle _title;
        private GUIStyle _heading;
        private GUIStyle _body;
        private GUIStyle _center;

        private readonly struct BattleLayout
        {
            public readonly float Scale;
            public readonly Vector2 Origin;
            public readonly float Width;
            public readonly float Height;
            public readonly Rect Dock;

            public BattleLayout(Rect safe)
            {
                Scale = Mathf.Max(.01f, Mathf.Min(safe.width / 750f, safe.height / 440f));
                Origin = new Vector2(safe.xMin, Screen.height - safe.yMax);
                Width = safe.width / Scale;
                Height = safe.height / Scale;
                Dock = new Rect(Width - 114f, (Height - 350f) * .5f + 14f, 100f, 350f);
            }

            public Vector2 ToHud(Vector2 screen) =>
                (new Vector2(screen.x, Screen.height - screen.y) - Origin) / Scale;

            public Rect Card(int index) => new(Dock.x + 8f, Dock.y + 35f + index * 74f, Dock.width - 16f, 68f);

            public int TowerAt(Vector2 hud)
            {
                for (int i = 0; i < TowerTypes.Length; i++)
                    if (Card(i).Contains(hud)) return i;
                return -1;
            }

            public bool BlocksField(Vector2 hud) =>
                hud.x < 0f || hud.y < 62f || hud.x > Width || hud.y > Height ||
                Dock.Contains(hud) || (hud.x < 219f && hud.y > Height - 111f) ||
                (hud.x > Width - 239f && hud.y > Height - 60f);
        }

        private void OnGUI()
        {
            if (_loading) return;
            if (_heading == null) CreateHudStyles();

            var hud = new BattleLayout(Screen.safeArea);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(hud.Origin, Quaternion.identity, new Vector3(hud.Scale, hud.Scale, 1f));
            if (_stageIndex < 0) DrawStageSelect(hud);
            else if (_game.IsFinished) DrawResult(hud);
            else DrawBattle(hud);
            GUI.matrix = previousMatrix;
        }

        private void DrawBattle(BattleLayout hud)
        {
            DrawStat(new Rect(12f, 14f, 86f, 31f), "Heart", _game.CurrentLives.ToString(), Cream);
            DrawStat(new Rect(105f, 14f, 91f, 31f), "Coin", _game.CurrentGold.ToString(), Gold);
            float center = hud.Width * .5f;
            Brand(new Rect(center - 154f, 6f, 308f, 38f));
            Label(new Rect(center - 126f, 44f, 252f, 18f), Campaign.Stages[_stageIndex].Title, _center, Cream);

            int wave = _spawner.IsSpawning ? _game.CurrentWave : _spawner.CompletedWaves;
            var waveRect = new Rect(hud.Width - 224f, 13f, 112f, 33f);
            Panel(waveRect, Ink, Rim);
            Label(waveRect, $"웨이브 {wave}/{_game.TotalWaves}", _center, Cream);
            if (Button(new Rect(hud.Width - 103f, 12f, 40f, 36f), _game.IsFastForward ? "2×" : "1×",
                new Color(.12f, .43f, .58f), !_game.IsPaused))
                _game.ToggleFastForward();
            if (Button(new Rect(hud.Width - 57f, 12f, 45f, 36f), _game.IsPaused ? "계속" : "정지", Ink))
                _game.SetPaused(!_game.IsPaused);

            DrawDock(hud);
            DrawSkills(hud);
            DrawBoss(hud);
            DrawWorkshop(hud);

            if (Button(new Rect(hud.Width - 238f, hud.Height - 49f, 133f, 36f),
                _spawner.IsSpawning ? "전투 중" : "웨이브 시작", Green, !_spawner.IsSpawning && !_game.IsPaused))
                _spawner.StartNextWave();
            if (Button(new Rect(hud.Width - 98f, hud.Height - 49f, 85f, 36f), "작전실", Ink))
                OpenStage(-1);

            if (Time.unscaledTime < _noticeUntil || _dragTower >= 0)
            {
                var notice = new Rect(center - 137f, hud.Height - 45f, 274f, 32f);
                Panel(notice, Ink, Rim);
                Label(notice, Time.unscaledTime < _noticeUntil ? _notice : "잔디에 놓아 수호자 배치", _center, Cream);
            }
        }

        private void DrawDock(BattleLayout hud)
        {
            Rect dock = hud.Dock;
            Color wood = new(.49f, .27f, .13f);
            Panel(dock, new Color(.98f, .81f, .55f), wood);
            Fill(new Rect(dock.x - 4f, dock.y, dock.width + 8f, 9f), wood, 5f);
            Fill(new Rect(dock.x - 4f, dock.yMax - 9f, dock.width + 8f, 9f), wood, 5f);
            Label(new Rect(dock.x, dock.y + 9f, dock.width, 24f), "수호자", _center, Ink);

            for (int i = 0; i < TowerTypes.Length; i++)
            {
                Rect card = hud.Card(i);
                Color tone = TowerColors[i];
                Color border = _dragTower == i ? new Color(.72f, 1f, .46f) : Color.Lerp(tone, Cream, .51f);
                Panel(card, Color.Lerp(tone, Ink, .20f), border);
                Image(new Rect(card.x + 4f, card.y + 1f, card.width - 8f, 49f), TowerArtwork[i],
                    _game.CurrentGold >= TowerCosts[i] ? Color.white : new Color(.80f, .80f, .80f));
                Fill(new Rect(card.x + 2f, card.yMax - 19f, card.width - 4f, 17f), new Color(.17f, .11f, .06f), 4f);
                Label(new Rect(card.x, card.yMax - 20f, card.width, 19f),
                    $"{TowerNames[i]} {TowerCosts[i]}", _center, Gold);
            }
        }

        private void DrawSkills(BattleLayout hud)
        {
            var hero = new Rect(13f, hud.Height - 104f, 76f, 76f);
            Circle(hero, new Color(.19f, .82f, .78f));
            Image(Inset(hero, 9f), "Leona", Color.white);
            Label(new Rect(8f, hero.yMax, 86f, 19f), $"레오나 Lv.{_hero.currentLevel}", _center, Cream);

            bool active = _spawner.IsSpawning && !_game.IsPaused && BloomEntity.ActiveBlooms.Count > 0;
            if (Skill(new Rect(97f, hud.Height - 83f, 52f, 52f), "화염", new Color(.90f, .36f, .10f),
                _hero.Skill1Remaining, _hero.skill1Cooldown, active, 0))
                _hero.ActivateSkill1();
            int unlock = _hero.currentLevel < _hero.skill2UnlockLevel ? _hero.skill2UnlockLevel : 0;
            if (Skill(new Rect(159f, hud.Height - 83f, 52f, 52f), "격려", new Color(.29f, .72f, 1f),
                _hero.Skill2Remaining, _hero.skill2Cooldown, active, unlock))
                _hero.ActivateSkill2();
        }

        private bool Skill(Rect rect, string name, Color tint, float remaining, float duration, bool active, int required)
        {
            bool ready = active && required == 0 && remaining <= 0f;
            Circle(rect, ready ? tint : Color.Lerp(tint, Ink, .46f));
            if (remaining > 0f)
                Fill(new Rect(rect.x + 10f, rect.yMax - 10f, (rect.width - 20f) * (1f - remaining / duration), 3f), Gold, 2f);
            string label = required > 0 ? $"Lv.{required}" : remaining > 0f ? $"{Mathf.CeilToInt(remaining)}" : name;
            Label(rect, label, _center, ready ? Cream : Color.Lerp(Cream, Ink, .26f));
            return Hit(rect, ready);
        }

        private void DrawBoss(BattleLayout hud)
        {
            if (_bossName == null || !_spawner.IsSpawning) return;
            foreach (var bloom in BloomEntity.ActiveBlooms)
            {
                if (!bloom.TryGetComponent(out BossBloomBehaviour boss) || boss.bossType == BossType.None) continue;
                var bar = new Rect(hud.Width * .5f - 118f, 64f, 236f, 24f);
                Panel(bar, Ink, Gold);
                Rect fill = Inset(bar, 4f);
                fill.width *= Mathf.Clamp01((float)bloom.currentHp / boss.maxBossHp);
                Fill(fill, new Color(.69f, .23f, .16f), 3f);
                Label(bar, _bossName, _center, Cream);
                break;
            }
        }

        private Rect WorkshopRect(BattleLayout hud) => _selectedTower == null
            ? Rect.zero : new Rect(hud.Width * .5f - 135f, hud.Height - 89f, 270f, 78f);

        private void DrawWorkshop(BattleLayout hud)
        {
            if (_selectedTower == null) return;
            Rect rect = WorkshopRect(hud);
            var tower = _selectedTower;
            int type = System.Array.IndexOf(TowerTypes, tower.archetype);
            if (type < 0) return;
            Panel(rect, Ink, Rim);
            Label(new Rect(rect.x + 9f, rect.y + 6f, rect.width - 43f, 24f),
                $"{TowerNames[type]} · 피해 {tower.damage} · 간격 {tower.fireInterval:0.00}초", _body, Cream);
            if (Button(new Rect(rect.xMax - 30f, rect.y + 4f, 25f, 22f), "X", Ink))
                _selectedTower = null;

            float width = (rect.width - 25f) / 4f;
            for (int path = 0; path < 3; path++)
            {
                string stat = path == 0 ? "화력" : path == 1 ? "연사" : "사거리";
                bool locked = tower.IsPathLocked(path);
                int cost = tower.nextUpgradeCosts[path];
                if (Button(new Rect(rect.x + 7f + (width + 4f) * path, rect.y + 37f, width, 32f),
                    locked ? $"{stat} 잠김" : $"{stat} {cost}", Green,
                    !_game.IsPaused && !locked && _game.CurrentGold >= cost))
                    tower.TryUpgradePath(path);
            }
            if (Button(new Rect(rect.x + 7f + (width + 4f) * 3, rect.y + 37f, width, 32f),
                $"판매 {tower.GetSellRefund()}", new Color(.43f, .23f, .16f), !_game.IsPaused))
            {
                tower.SellTower();
                _selectedTower = null;
            }
        }

        private void DrawStageSelect(BattleLayout hud)
        {
            Shade(hud);
            var frame = new Rect(hud.Width * .5f - 267f, (hud.Height - 410f) * .5f, 534f, 410f);
            Panel(frame, Ink, Rim);
            Brand(new Rect(frame.x, frame.y + 13f, frame.width, 36f));
            float x = frame.x + 17f;
            float width = frame.width - 34f;
            float tab = (width - 12f) / Campaign.Chapters.Length;
            for (int chapter = 0; chapter < Campaign.Chapters.Length; chapter++)
            {
                if (Button(new Rect(x + (tab + 6f) * chapter, frame.y + 58f, tab, 34f),
                    Campaign.Chapters[chapter], chapter == _chapter ? Green : Ink))
                    _chapter = chapter;
            }

            int unlocked = Campaign.LastUnlocked;
            for (int i = 0; i < Campaign.StagesPerChapter; i++)
            {
                int index = _chapter * Campaign.StagesPerChapter + i;
                CampaignStage stage = Campaign.Stages[index];
                int stars = Campaign.Stars(index);
                string progress = index > unlocked ? "잠김" : stars > 0 ? $"별 {stars}/3" : "도전";
                float y = frame.y + 105f + i * 96f;
                if (Button(new Rect(x, y, width, 34f), $"{index + 1}. {stage.Title}   ·   {stage.Waves.Count} 웨이브   ·   {progress}",
                    Green, index <= unlocked))
                    OpenStage(index);
                Label(new Rect(x + 5f, y + 38f, width - 10f, 54f), stage.Briefing, _body, Cream);
            }
        }

        private void DrawResult(BattleLayout hud)
        {
            Shade(hud);
            bool cleared = _game.IsStageClear;
            bool next = cleared && _stageIndex + 1 < Campaign.Stages.Length;
            var frame = new Rect(hud.Width * .5f - 220f, (hud.Height - 230f) * .5f, 440f, 230f);
            Panel(frame, Ink, cleared ? Gold : Rim);
            Label(new Rect(frame.x + 15f, frame.y + 9f, 410f, 34f),
                !cleared ? "방어선 붕괴" : next ? "스테이지 클리어" : "캠페인 완료", _heading, Gold);
            string result = cleared ? $"별 {_starsEarned}/3   ·   코어 {_game.CurrentLives}/{Campaign.Stages[_stageIndex].Lives}"
                : $"완료한 웨이브 {_spawner.CompletedWaves}/{_game.TotalWaves}";
            Label(new Rect(frame.x + 15f, frame.y + 50f, 410f, 26f), result, _body, Cream);
            string story = cleared ? Campaign.Stages[_stageIndex].Debrief : "코어가 무너졌습니다. 굽은 길을 여러 방향에서 공격하도록 배치를 바꿔 보세요.";
            Label(new Rect(frame.x + 15f, frame.y + 84f, 410f, 80f), story, _body, Cream);
            if (Button(new Rect(frame.x + 14f, frame.yMax - 54f, 200f, 40f), "작전실", Ink))
                OpenStage(-1);
            if (Button(new Rect(frame.x + 224f, frame.yMax - 54f, 202f, 40f),
                next ? "다음 스테이지" : "다시 도전", Green))
                OpenStage(next ? _stageIndex + 1 : _stageIndex);
        }

        private void DrawStat(Rect rect, string icon, string value, Color color)
        {
            Panel(rect, Ink, Rim);
            Image(new Rect(rect.x + 2f, rect.y - 4f, 38f, 38f), icon, Color.white);
            Label(new Rect(rect.x + 34f, rect.y, rect.width - 37f, rect.height), value, _center, color);
        }

        private void Brand(Rect rect)
        {
            Rect shadow = rect;
            shadow.position += new Vector2(1.4f, 2.4f);
            Label(shadow, "Astral Guardians", _title, new Color(.13f, .16f, .22f));
            Label(rect, "Astral Guardians", _title, Cream);
        }

        private void Circle(Rect rect, Color tint)
        {
            Image(rect, "Skill", new Color(.04f, .10f, .12f, .95f));
            Image(Inset(rect, 2f), "Ring", tint);
            Image(Inset(rect, 4f), "Glow", tint);
        }

        private void Image(Rect rect, string name, Color tint)
        {
            var texture = _art.Texture(name);
            if (texture == null) return;
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        private bool Button(Rect rect, string caption, Color background, bool enabled = true)
        {
            bool hover = enabled && rect.Contains(Event.current.mousePosition);
            Panel(rect, enabled ? Color.Lerp(background, Cream, hover ? .17f : .03f) : Color.Lerp(Ink, background, .24f),
                enabled ? Rim : Color.Lerp(Ink, Rim, .43f));
            Label(rect, caption, _center, enabled ? Cream : new Color(.67f, .72f, .66f));
            return Hit(rect, enabled);
        }

        private static bool Hit(Rect rect, bool enabled)
        {
            bool previous = GUI.enabled;
            GUI.enabled = enabled;
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = previous;
            return clicked;
        }

        private static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect, text, style);
            GUI.contentColor = previous;
        }

        private static void Shade(BattleLayout hud) =>
            Fill(new Rect(0f, 0f, hud.Width, hud.Height), new Color(.025f, .075f, .060f, .48f), 0f);

        private static void Panel(Rect rect, Color fill, Color border)
        {
            Fill(rect, border, 7f);
            Fill(Inset(rect, 1.4f), fill, 6f);
        }

        private static void Fill(Rect rect, Color color, float radius)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        private static Rect Inset(Rect rect, float amount) =>
            new(rect.x + amount, rect.y + amount, rect.width - amount * 2f, rect.height - amount * 2f);

        private void CreateHudStyles()
        {
            _heading = new GUIStyle(GUI.skin.label)
            {
                font = _font, fontSize = 23, fontStyle = FontStyle.Bold, normal = { textColor = Color.white }
            };
            _title = new GUIStyle(_heading)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 29, fontStyle = FontStyle.BoldAndItalic
            };
            _body = new GUIStyle(GUI.skin.label)
            {
                font = _font, fontSize = 14, wordWrap = true, normal = { textColor = Color.white }
            };
            _center = new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Bold };
        }
    }
}
