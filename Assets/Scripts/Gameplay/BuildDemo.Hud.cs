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
        private GUIStyle _centerHeading;
        private GUIStyle _victoryDebrief;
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
                Dock = new Rect(Width - 114f, 56f, 100f, Mathf.Min(350f, Height - 116f));
            }

            public Vector2 ToHud(Vector2 screen) =>
                (new Vector2(screen.x, Screen.height - screen.y) - Origin) / Scale;

            public Rect Card(int index)
            {
                float step = (Dock.height - 41f) / TowerTypes.Length;
                return new Rect(Dock.x + 8f, Dock.y + 32f + index * step, Dock.width - 16f, step - 4f);
            }

            public int TowerAt(Vector2 hud)
            {
                for (int i = 0; i < TowerTypes.Length; i++)
                    if (Card(i).Contains(hud)) return i;
                return -1;
            }

            public bool BlocksField(Vector2 hud) =>
                hud.x < 0f || hud.y < 62f || hud.x > Width || hud.y > Height ||
                Dock.Contains(hud) || (hud.x < 219f && hud.y > Height - 142f) ||
                (hud.x > Width - 239f && hud.y > Height - 60f);
        }

        private void OnGUI()
        {
            if (_loading) return;
            if (_heading == null) CreateHudStyles();

            var hud = new BattleLayout(Screen.safeArea);
            if (LaunchSplashVisible)
            {
                DrawLaunchSplash(hud);
                return;
            }
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(hud.Origin, Quaternion.identity, new Vector3(hud.Scale, hud.Scale, 1f));
            bool previousEnabled = GUI.enabled;
            bool modal = _dialog != ScreenDialog.None;
            if (modal) GUI.enabled = false;
            if (_stageIndex < 0)
                DrawStageSelect(hud);
            else if (_game.IsFinished)
            {
                GUI.enabled = false;
                DrawBattle(hud);
                GUI.enabled = previousEnabled && !modal;
                DrawResult(hud);
            }
            else
            {
                DrawBattle(hud);
                if (!modal)
                {
                    if (_spawner.WarningBoss != BossType.None) DrawBossWarning(hud);
                    else DrawBattleIntro(hud);
                }
            }
            GUI.enabled = previousEnabled;
            if (modal) DrawDialog(hud);
            DrawCaptureNotice(hud);
            GUI.matrix = previousMatrix;
        }

        private void DrawBattleIntro(BattleLayout hud)
        {
            float age = Time.unscaledTime - _sceneEnteredAt;
            if (age < .52f)
                DimScreen(new Color(.018f, .04f, .044f, (.52f - age) * 1.8f));
            if (age < 2.2f)
            {
                var banner = new Rect(hud.Width * .5f - 210f, hud.Height * .22f, 420f, 61f);
                Panel(banner, Ink, Gold);
                Label(new Rect(banner.x, banner.y, banner.width, 23f), Campaign.Chapters[_chapter], _center, Gold);
                Label(new Rect(banner.x, banner.y + 22f, banner.width, 36f),
                    $"{_stageIndex + 1}. {Campaign.Stages[_stageIndex].Title}", _center, Cream);
            }
            else if (Time.unscaledTime < _waveBannerUntil)
            {
                var banner = new Rect(hud.Width * .5f - 92f, hud.Height * .18f, 184f, 31f);
                Panel(banner, Ink, Rim);
                Label(banner, $"웨이브 {_game.CurrentWave} 시작", _center, Cream);
            }
        }

        private void DrawDialog(BattleLayout hud)
        {
            Shade();
            var box = new Rect(hud.Width * .5f - 184f, hud.Height * .5f - 109f, 368f, 218f);
            Panel(box, Ink, Gold);
            string heading = _dialog switch
            {
                ScreenDialog.Restart => "스테이지 재시작",
                ScreenDialog.ExitBattle => "메인으로 돌아가기",
                ScreenDialog.Quit => "게임 종료",
                _ => "일시정지"
            };
            Label(new Rect(box.x + 16f, box.y + 10f, box.width - 32f, 37f), heading, _heading, Cream);
            if (_dialog == ScreenDialog.Pause)
            {
                if (WorldButton(new Rect(box.x + 13f, box.y + 151f, 110f, 35f), _armory.Music ? "음악 켜짐" : "음악 꺼짐"))
                    SaveSettings(!_armory.Music, _armory.Effects, _armory.Notices, _armory.LowEffects);
                if (WorldButton(new Rect(box.x + 128f, box.y + 151f, 110f, 35f), _armory.Effects ? "효과음 켜짐" : "효과음 꺼짐"))
                    SaveSettings(_armory.Music, !_armory.Effects, _armory.Notices, _armory.LowEffects);
                if (WorldButton(new Rect(box.x + 243f, box.y + 151f, 110f, 35f), _armory.AutoWave ? "자동 진행 켜짐" : "자동 진행 꺼짐"))
                    _armory.ToggleAutoWave();
                if (Button(new Rect(box.x + 16f, box.y + 53f, box.width - 32f, 37f), "계속하기", Green))
                    CloseDialog();
                if (Button(new Rect(box.x + 16f, box.y + 104f, 160f, 40f), "재시작", Ink))
                    OpenDialog(ScreenDialog.Restart);
                if (Button(new Rect(box.x + 190f, box.y + 104f, 162f, 40f), "메인", Ink))
                    OpenDialog(ScreenDialog.ExitBattle);
                return;
            }

            Label(new Rect(box.x + 16f, box.y + 55f, box.width - 32f, 48f),
                _dialog == ScreenDialog.Quit ? "게임을 종료할까요? 완료 기록은 저장됩니다."
                    : "현재 전투 진행 상황만 초기화됩니다.", _body, Cream);
            if (Button(new Rect(box.x + 16f, box.y + 117f, 160f, 42f), "취소", Green))
            {
                CloseDialog();
                return;
            }
            if (!Button(new Rect(box.x + 190f, box.y + 117f, 162f, 42f), "확인", new Color(.53f, .23f, .16f))) return;
            switch (_dialog)
            {
                case ScreenDialog.Restart: OpenStage(_stageIndex); break;
                case ScreenDialog.ExitBattle: OpenStage(-1); break;
                case ScreenDialog.Quit:
                    CloseDialog();
                    Application.Quit();
                    break;
            }
        }

        private void DrawBattle(BattleLayout hud)
        {
            DrawPlacementGuide(hud);
            DrawEnemyHealth(hud);
            DrawStat(new Rect(12f, 14f, 86f, 31f), "Heart", _game.CurrentLives.ToString(), Cream);
            DrawStat(new Rect(105f, 14f, 91f, 31f), "Coin", _game.CurrentGold.ToString(), Gold);
            float center = hud.Width * .5f;
            float headingWidth = Mathf.Min(324f, hud.Width - 478f);
            Brand(new Rect(center - headingWidth * .5f, 6f, headingWidth, 38f));
            var mission = new Rect(center - headingWidth * .5f, 44f, headingWidth, 20f);
            DrawHudTag(mission);
            Label(mission, Campaign.Stages[_stageIndex].Objective, _center, Cream);

            int wave = _spawner.IsSpawning ? _game.CurrentWave : _spawner.CompletedWaves;
            var waveRect = new Rect(hud.Width - 224f, 13f, 112f, 33f);
            DrawHudTag(waveRect);
            Label(Inset(waveRect, 4f), $"웨이브 {wave}/{_game.TotalWaves}", _center, Cream);
            if (WorldButton(new Rect(hud.Width - 103f, 12f, 40f, 36f), _game.IsFastForward ? "2×" : "1×",
                enabled: !_game.IsPaused))
                _game.ToggleFastForward();
            if (WorldButton(new Rect(hud.Width - 57f, 12f, 45f, 36f), "메뉴"))
                OpenDialog(ScreenDialog.Pause);

            DrawDock(hud);
            DrawSkills(hud);
            DrawBoss(hud);
            DrawWorkshop(hud);
            DrawBattleBoosters(hud);

            if (WorldButton(new Rect(hud.Width - 238f, hud.Height - 49f, 133f, 36f),
                _spawner.IsSpawning ? "전투 중" : _openingCountdown > 0f
                    ? $"{Mathf.CeilToInt(_openingCountdown)}초 후 시작" : "웨이브 시작", true, !_spawner.IsSpawning && !_game.IsPaused))
                _spawner.StartNextWave();
            if (Button(new Rect(hud.Width - 98f, hud.Height - 49f, 85f, 36f), "메인", Ink))
                OpenDialog(ScreenDialog.ExitBattle);

            if (Time.unscaledTime < _noticeUntil || _dragTower >= 0)
            {
                var notice = new Rect(center - 137f, hud.Height - 45f, 274f, 32f);
                Panel(notice, Ink, Rim);
                Label(notice, Time.unscaledTime < _noticeUntil ? _notice : "초록색 칸에 타워를 놓으세요.", _center, Cream);
            }
        }

        private void DrawPlacementGuide(BattleLayout hud)
        {
            if (Event.current.type != EventType.Repaint || _dragTower < 0 ||
                _game.IsPaused || _dialog != ScreenDialog.None ||
                _spawner.WarningBoss != BossType.None || _game.CurrentGold < TowerCosts[_dragTower]) return;

            Vector3 highlighted = _placementPreview.transform.position;
            foreach (Vector3 position in _placementCells)
            {
                if (!CanUsePlacementCell(hud, position)) continue;
                bool active = _placementPreview.enabled && position == highlighted;
                Rect cell = PlacementCellRect(hud, position);
                Fill(cell, active ? new Color(.77f, 1f, .79f, .94f) : new Color(.52f, 1f, .65f, .63f), 5f);
                Fill(Inset(cell, active ? 2.4f : 1.3f),
                    active ? new Color(.14f, .55f, .33f, .47f) : new Color(.14f, .44f, .25f, .39f), 4f);
            }
        }

        private void DrawDock(BattleLayout hud)
        {
            Rect dock = hud.Dock;
            DrawDockParchment(dock);
            var title = new Rect(dock.x + 3f, dock.y + 5f, dock.width - 6f, 24f);
            Label(title, "타워", _center, new Color(.26f, .135f, .075f));

            for (int slot = 0; slot < _equippedTowers.Length; slot++)
            {
                int i = _equippedTowers[slot];
                Rect card = hud.Card(slot);
                Color tone = TowerColors[i];
                PaintedCard(card, tone, _dragTower == i);
                Image(new Rect(card.x + 4f, card.y + 1f, card.width - 8f, card.height - 19f), ArmoryTowerArt(i),
                    _game.CurrentGold >= TowerCosts[i] ? Color.white : new Color(.80f, .80f, .80f));
                Fill(new Rect(card.x + 2f, card.yMax - 19f, card.width - 4f, 17f), new Color(.17f, .11f, .06f), 4f);
                Label(new Rect(card.x, card.yMax - 20f, card.width, 19f),
                    $"{TowerNames[i]} {TowerCosts[i]}", _center, Gold);
            }
        }

        private void DrawDockParchment(Rect dock)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D parchment = _art.Texture("BattleParchment");
            float x = dock.x - 14f;
            float width = dock.width + 28f;
            const float rollHeight = 27f;
            const float rollUvHeight = .14f;
            GUI.DrawTextureWithTexCoords(new Rect(x, dock.y, width, rollHeight),
                parchment, new Rect(0f, 1f - rollUvHeight, 1f, rollUvHeight));
            GUI.DrawTextureWithTexCoords(new Rect(x, dock.y + rollHeight, width, dock.height - 2f * rollHeight),
                parchment, new Rect(0f, rollUvHeight, 1f, 1f - 2f * rollUvHeight));
            GUI.DrawTextureWithTexCoords(new Rect(x, dock.yMax - rollHeight, width, rollHeight),
                parchment, new Rect(0f, 0f, 1f, rollUvHeight));
        }

        private string BattleHeroArtwork() =>
            _hero.heroId == HeroId.Leona && _hero.currentLevel >= 3 && _armory.Skin == 0 ? "LeonaElite" : CurrentHeroArt();

        private void DrawSkills(BattleLayout hud)
        {
            var hero = new Rect(13f, hud.Height - 104f, 76f, 76f);
            Circle(hero, new Color(.19f, .82f, .78f));
            int heroIndex = (int)_hero.heroId;
            Image(Inset(hero, 9f), BattleHeroArtwork(), Color.white);
            Label(new Rect(8f, hero.yMax, 86f, 19f), $"{HeroNames[heroIndex]} Lv.{_hero.currentLevel}", _center, Cream);

            bool active = _spawner.IsSpawning && _spawner.WarningBoss == BossType.None && !_game.IsPaused && BloomEntity.ActiveBlooms.Count > 0;
            if (Skill(new Rect(97f, hud.Height - 83f, 52f, 52f), SkillOne[heroIndex], "FlameSkill", new Color(.90f, .36f, .10f),
                _hero.Skill1Remaining, _hero.skill1Cooldown, active, 0))
                _hero.ActivateSkill1();
            int unlock = _hero.currentLevel < _hero.skill2UnlockLevel ? _hero.skill2UnlockLevel : 0;
            if (Skill(new Rect(159f, hud.Height - 83f, 52f, 52f), SkillTwo[heroIndex], "RallySkill", new Color(.29f, .72f, 1f),
                _hero.Skill2Remaining, _hero.skill2Cooldown, active, unlock))
                _hero.ActivateSkill2();
        }

        private bool Skill(Rect rect, string name, string icon, Color tint, float remaining, float duration, bool active, int required)
        {
            bool ready = active && required == 0 && remaining <= 0f;
            Circle(rect, ready ? tint : Color.Lerp(tint, Ink, .46f));
            Image(Inset(rect, 5f), icon, ready ? Color.white : new Color(.56f, .63f, .66f, .72f));
            if (remaining > 0f)
                Fill(new Rect(rect.x + 10f, rect.yMax - 10f, (rect.width - 20f) * (1f - remaining / duration), 3f), Gold, 2f);
            string label = required > 0 ? $"Lv.{required}" : remaining > 0f ? $"{Mathf.CeilToInt(remaining)}" : name;
            Label(rect, label, _center, ready ? Cream : Color.Lerp(Cream, Ink, .26f));
            return Hit(rect, ready);
        }

        private void DrawEnemyHealth(BattleLayout hud)
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (BloomEntity enemy in BloomEntity.ActiveBlooms)
            {
                if (enemy.currentHp <= 0 || enemy.currentHp >= enemy.MaxHealth || enemy.currentType == BloomType.Moab) continue;
                Vector2 point = hud.ToHud(_camera.WorldToScreenPoint(enemy.transform.position + Vector3.up * .55f));
                if (hud.BlocksField(point)) continue;
                var bar = new Rect(point.x - 13f, point.y, 26f, 5f);
                Fill(bar, Ink, 2.5f);
                Rect fill = Inset(bar, 1f);
                fill.width *= Mathf.Clamp01((float)enemy.currentHp / enemy.MaxHealth);
                Fill(fill, new Color(.99f, .27f, .18f), 1.5f);
            }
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

        private bool _showUpgradePaths;

        private Rect WorkshopRect(BattleLayout hud)
        {
            if (_selectedTower == null) return Rect.zero;
            Vector3 screen = _camera.WorldToScreenPoint(_selectedTower.transform.position);
            Vector2 center = hud.ToHud(screen);
            center.x = Mathf.Clamp(center.x, 185f, hud.Width - 245f);
            center.y = Mathf.Clamp(center.y, 155f, hud.Height - 147f);
            return new Rect(center.x - 122f, center.y - 104f, 244f, 210f);
        }

        private bool TowerAction(Rect rect, string art, string label, bool enabled)
        {
            Circle(rect, Color.cyan);
            Image(Inset(rect, 5f), art, enabled ? Color.white : Rim);
            var tag = new Rect(rect.x - 13f, rect.yMax - 4f, rect.width + 26f, 25f);
            Panel(tag, Ink, Rim);
            Label(tag, label, _center, Cream);
            return Hit(new Rect(rect.x, rect.y, rect.width, rect.height + 20f), enabled);
        }

        private void DrawWorkshop(BattleLayout hud)
        {
            var tower = _selectedTower;
            if (tower == null) return;
            Rect menu = WorkshopRect(hud);
            Vector2 center = menu.center;
            int type = System.Array.IndexOf(TowerTypes, tower.archetype);
            if (type < 0) return;
            bool usable = !_game.IsPaused && _spawner.WarningBoss == BossType.None;
            if (TowerAction(new Rect(center.x - 29f, menu.y, 58f, 58f), "UpgradeCoin", "강화", usable))
                _showUpgradePaths = !_showUpgradePaths;

            int priority = (int)tower.Priority;
            string[] names = { "선두", "후미", "강한 적", "가까운 적" };
            if (TowerAction(new Rect(menu.x, center.y - 29f, 58f, 58f), "TargetCoin", names[priority], usable))
                tower.CycleTargetPriority(1);
            if (TowerAction(new Rect(menu.xMax - 58f, center.y - 29f, 58f, 58f), "SellCoin",
                $"판매 {tower.GetSellRefund()}", usable))
            {
                tower.SellTower();
                _selectedTower = null;
                return;
            }

            var info = new Rect(center.x - 79f, center.y + 31f, 158f, 29f);
            Panel(info, Ink, Rim);
            Label(info, $"{TowerNames[type]}  ·  피해 {tower.damage}", _center, Cream);
            if (!_showUpgradePaths) return;
            string[] paths = { "화력", "연사", "사거리" };
            for (int i = 0; i < paths.Length; i++)
            {
                int cost = tower.nextUpgradeCosts[i];
                if (WorldButton(new Rect(menu.x + i * 82f, center.y + 66f, 80f, 37f),
                    tower.IsPathLocked(i) ? "잠김" : $"{paths[i]} {cost}", true,
                    usable && !tower.IsPathLocked(i) && _game.CurrentGold >= cost))
                    tower.TryUpgradePath(i);
            }
        }

        private void DrawResult(BattleLayout hud)
        {
            Shade();
            if (!_game.IsStageClear)
            {
                DrawDefeat(hud);
                return;
            }

            DrawVictory(hud);
        }

        private void DrawVictory(BattleLayout hud)
        {
            float x = hud.Width * .5f;
            float y = Mathf.Max(4f, (hud.Height - 426f) * .5f);
            float elapsed = Time.unscaledTime - _victoryAt;
            bool next = _stageIndex + 1 < Campaign.Stages.Length;
            var frame = new Rect(x - 195f, y + 199f, 390f, 157f);
            if (!_armory.LowEffects)
            {
                Image(new Rect(x - 345f, y - 14f, 690f, 412f), "Glow",
                    new Color(1f, .72f, .23f, .91f), ScaleMode.StretchToFill);
                DrawVictorySparks(x, y, elapsed);
            }

            TitlePlaque(new Rect(x - 233f, y + 9f, 466f, 71f), next ? "STAGE CLEAR" : "CAMPAIGN CLEAR", "ClearBanner");
            for (int i = 0; i < 3; i++)
            {
                float size = i == 1 ? 85f : 67f;
                float entrance = Mathf.SmoothStep(.35f, 1f, Mathf.Clamp01((elapsed - i * .12f) / .30f));
                size *= entrance;
                float cx = x + (i - 1) * 77f;
                float cy = y + (i == 1 ? 113f : 128f);
                Image(new Rect(cx - size * .5f, cy - size * .5f, size, size), "ClearStar",
                    i < _starsEarned ? Color.white : new Color(.33f, .37f, .43f, .84f));
            }

            WorldFrame(frame);
            Image(Inset(frame, 15f), "VictoryGrove", new Color(.77f, .69f, .51f, .39f), ScaleMode.ScaleAndCrop);
            float chestLift = _armory.LowEffects ? 0f : Mathf.SmoothStep(12f, 0f, Mathf.Clamp01(elapsed * 3f));
            Image(new Rect(x - 77f, y + 151f + chestLift, 154f, 91f), "ClearChest", Color.white);
            Label(new Rect(frame.x + 16f, frame.y + 9f, 105f, 24f), $"STAGE {_stageIndex + 1}", _center, Gold);
            Label(new Rect(frame.xMax - 121f, frame.y + 9f, 105f, 24f), "보상", _center, Gold);

            DrawVictoryReward(new Rect(frame.x + 17f, frame.y + 37f, 114f, 52f), "Coin", "골드", _clearGold, Gold);
            DrawVictoryReward(new Rect(frame.x + 138f, frame.y + 37f, 114f, 52f), "Gem", "보석", _clearGems,
                new Color(.40f, .86f, 1f));
            DrawVictoryReward(new Rect(frame.x + 259f, frame.y + 37f, 114f, 52f), "RuneLight", "룬 조각", _clearShards,
                new Color(.76f, .77f, 1f));

            var xp = new Rect(frame.x + 17f, frame.y + 96f, frame.width - 34f, 49f);
            Panel(xp, Ink, Gold);
            Circle(new Rect(xp.x + 4f, xp.y + 3f, 43f, 43f), Gold);
            Image(new Rect(xp.x + 8f, xp.y + 6f, 35f, 37f), BattleHeroArtwork(), Color.white);
            Label(new Rect(xp.x + 55f, xp.y + 3f, xp.width - 64f, 18f),
                $"{HeroNames[(int)_hero.heroId]} · 전투 Lv.{_hero.currentLevel}", _center, Cream);

            var bar = new Rect(xp.x + 60f, xp.y + 24f, xp.width - 72f, 17f);
            Panel(bar, new Color(.25f, .14f, .10f), Gold);
            Rect progress = Inset(bar, 2.5f);
            float progressRatio = _hero.currentLevel >= _hero.maxLevel ? 1f : _hero.currentXp / _hero.xpToNextLevel;
            progress.width *= Mathf.Clamp01(progressRatio) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed * 2f));
            Fill(progress, Gold, 3f);
            Label(bar, _hero.currentLevel >= _hero.maxLevel ? "최대 레벨" :
                $"경험치 {_hero.currentXp:0} / {_hero.xpToNextLevel:0}", _center, Cream);

            Label(new Rect(x - 295f, y + 356f, 590f, 31f), Campaign.Stages[_stageIndex].Debrief, _victoryDebrief, Cream);
            const float homeWidth = 75f, actionWidth = 155f, gap = 8f;
            float buttonY = y + 388f;
            float left = x - (homeWidth + (next ? 2f : 1f) * (actionWidth + gap)) * .5f;
            if (WorldButton(new Rect(left, buttonY + 3f, homeWidth, 36f), "메인")) OpenStage(-1);
            float replayX = left + homeWidth + gap;
            if (WorldButton(new Rect(replayX, buttonY, actionWidth, 42f), "REPLAY", style: _centerHeading))
                OpenStage(_stageIndex);
            if (next && WorldButton(new Rect(replayX + actionWidth + gap, buttonY, actionWidth, 42f), "NEXT", true, style: _centerHeading))
            {
                _requestedPreparation = _stageIndex + 1;
                OpenStage(-1);
            }
        }

        private void DrawVictoryReward(Rect rect, string art, string title, int amount, Color tone)
        {
            PaintedCard(rect, Color.Lerp(tone, new Color(.18f, .13f, .12f), .75f), amount > 0);
            Image(new Rect(rect.x + 7f, rect.y + 5f, 44f, 42f), art, Color.white);
            Label(new Rect(rect.x + 49f, rect.y + 5f, rect.width - 52f, 17f), title, _center, Cream);
            Label(new Rect(rect.x + 49f, rect.y + 22f, rect.width - 52f, 25f), $"+{amount:N0}", _centerHeading, tone);
        }

        private void DrawVictorySparks(float center, float y, float elapsed)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < 26; i++)
            {
                float phase = Mathf.Repeat(elapsed * (.25f + i % 4 * .04f) + i * .137f, 1f);
                float angle = i * 2.399963f;
                float x = center + Mathf.Cos(angle) * (110f + 153f * phase);
                float height = y + 170f + Mathf.Sin(angle) * (80f + 108f * phase);
                float size = 5f + i % 4 * 2f;
                Color tint = i % 5 == 0 ? new Color(.39f, .86f, 1f) : Gold;
                tint.a = Mathf.Sin(phase * Mathf.PI) * .72f;
                Image(new Rect(x, height, size, size), "GoldStar", tint);
            }
        }

        private void DrawDefeat(BattleLayout hud)
        {
            const float width = 470f, height = 282f;
            Vector2 center = hud.ToHud(new Vector2(Screen.width * .5f, Screen.height * .5f));
            center.x = Mathf.Clamp(center.x, width * .5f, hud.Width - width * .5f);
            center.y = Mathf.Clamp(center.y, height * .5f, hud.Height - height * .5f);
            var frame = new Rect(center.x - width * .5f, center.y - height * .5f, width, height);
            WorldFrame(frame);

            var header = new Rect(center.x - 169f, frame.y + 4f, 338f, 53f);
            Image(header, "ArmoryPlaque", Color.white, ScaleMode.StretchToFill);
            Label(header, "임무 실패", _title, Gold);
            Label(new Rect(frame.x + 16f, frame.y + 62f, width - 32f, 21f),
                $"스테이지 {_stageIndex + 1} · 웨이브 {_game.CurrentWave}/{_game.TotalWaves}", _center, Cream);

            DrawDefeatCard(new Rect(center.x - 179f, frame.y + 97f, 113f, 114f), "ArcherElite", "타워 강화",
                new Color(.23f, .36f, .23f));
            DrawDefeatCard(new Rect(center.x - 56.5f, frame.y + 97f, 113f, 114f), "ForgeSword", "무기 강화",
                new Color(.42f, .23f, .15f));
            DrawDefeatCard(new Rect(center.x + 66f, frame.y + 97f, 113f, 114f), "FrostShot", "빙결 폭탄",
                new Color(.13f, .29f, .40f));

            if (WorldButton(new Rect(center.x - 160f, frame.y + 225f, 153f, 42f), "메인"))
                OpenStage(-1);
            if (WorldButton(new Rect(center.x + 7f, frame.y + 225f, 153f, 42f), "다시 도전", true))
                OpenStage(_stageIndex);
        }

        private void DrawDefeatCard(Rect rect, string art, string caption, Color tint)
        {
            Panel(rect, tint, Rim);
            Image(new Rect(rect.x + 14f, rect.y + 7f, rect.width - 28f, 77f), art, Color.white);
            var label = new Rect(rect.x + 4f, rect.yMax - 26f, rect.width - 8f, 22f);
            Fill(label, Ink, 4f);
            Label(label, caption, _center, Cream);
        }

        private void DrawStat(Rect rect, string icon, string value, Color color)
        {
            DrawHudTag(rect);
            Image(new Rect(rect.x + 2f, rect.y - 4f, 38f, 38f), icon, Color.white);
            Label(new Rect(rect.x + 34f, rect.y, rect.width - 37f, rect.height), value, _center, color);
        }

        private static void DrawHudTag(Rect rect)
        {
            float radius = Mathf.Min(10f, rect.height * .5f);
            Fill(rect, new Color(.025f, .09f, .10f, .82f), radius);
        }

        private void Brand(Rect rect)
        {
            Rect shadow = Inset(rect, -3f);
            if (!_armory.LowEffects)
                Image(shadow, "Glow", new Color(.16f, .40f, .40f, .54f), ScaleMode.StretchToFill);
            Color outline = new(.055f, .10f, .16f);
            Label(new Rect(rect.x - 1.5f, rect.y, rect.width, rect.height), "Astral Guardians", _title, outline);
            Label(new Rect(rect.x + 1.5f, rect.y, rect.width, rect.height), "Astral Guardians", _title, outline);
            Label(new Rect(rect.x, rect.y + 2f, rect.width, rect.height), "Astral Guardians", _title, outline);
            Label(rect, "Astral Guardians", _title, Cream);
        }

        private void Circle(Rect rect, Color tint)
        {
            Image(rect, "Skill", new Color(.04f, .10f, .12f, .95f));
            Image(Inset(rect, 2f), "Ring", tint);
            Image(Inset(rect, 4f), "Glow", tint);
        }

        private void Image(Rect rect, string name, Color tint, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            var texture = _art.Texture(name);
            if (texture == null) return;
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, texture, mode, true);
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
            GUI.enabled = previous && enabled;
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = previous;
            return clicked;
        }

        private static readonly GUIContent HudLabel = new();

        private static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            Color previous = GUI.contentColor;
            int fontSize = style.fontSize;
            HudLabel.text = text;
            while (style.fontSize > 9 &&
                (style.CalcHeight(HudLabel, rect.width) > rect.height ||
                    (!style.wordWrap && style.CalcSize(HudLabel).x > rect.width)))
                style.fontSize--;

            GUI.contentColor = color;
            GUI.Label(rect, HudLabel, style);
            style.fontSize = fontSize;
            GUI.contentColor = previous;
        }

        private static void Shade() => DimScreen(new Color(.015f, .038f, .047f, .60f));

        private static void DimScreen(Color color)
        {
            // Dim the entire rendered screen, including the space outside the safe-area HUD.
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), color, 0f);
            GUI.matrix = previous;
        }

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
            Font displayFont = Resources.Load<Font>("CampaignSansDisplay") ?? _font;
            _heading = new GUIStyle(GUI.skin.label)
            {
                font = displayFont, fontSize = 23, padding = new RectOffset(0, 0, 0, 0),
                fontStyle = FontStyle.Normal, normal = { textColor = Color.white }
            };
            _title = new GUIStyle(_heading)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 25
            };
            _centerHeading = new GUIStyle(_heading) { alignment = TextAnchor.MiddleCenter };
            _body = new GUIStyle(GUI.skin.label)
            {
                font = _font, fontSize = 14, padding = new RectOffset(0, 0, 0, 0),
                wordWrap = true, normal = { textColor = Color.white }
            };
            _center = new GUIStyle(_body)
            {
                font = displayFont, alignment = TextAnchor.MiddleCenter, wordWrap = false
            };
            _victoryDebrief = new GUIStyle(_center) { fontSize = 12, wordWrap = true };
        }
    }
}
