using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly WorldPanel[] ServiceTabs =
        {
            WorldPanel.Profile, WorldPanel.Daily, WorldPanel.Missions, WorldPanel.Mail, WorldPanel.Leaderboard,
            WorldPanel.SeasonPass, WorldPanel.Patrol, WorldPanel.Runes, WorldPanel.Treasure, WorldPanel.Skins,
            WorldPanel.Achievements, WorldPanel.Forge, WorldPanel.Tech, WorldPanel.Bestiary, WorldPanel.Inventory
        };

        private static readonly string[] ServiceNames =
        {
            "프로필", "출석 보상", "일일 퀘스트", "우편함", "명예의 전당", "시즌 보상", "순찰 보상",
            "별빛 룬", "보물 상자", "영웅 스킨", "업적", "대장간", "타워 연구", "침식체 도감", "인벤토리"
        };
        private static readonly string[] ServiceArt =
        {
            "Leona", "QuestChest", "QuestScroll", "Mail", "CrownGold", "DailyGrand", "PatrolClock",
            "RuneVoid", "RoyalChest", "LeonaElite", "Trophy", "Anvil", "TechStone", "SwampSlime", "QuestChest"
        };
        private static readonly string[] Skins = { "Leona", "LeonaElite", "LeonaShadow", "LeonaSummer" };
        private static readonly string[] SkinNames = { "새벽 기사", "황금 기사", "그림자 기사", "여름 수호자" };
        private static readonly string[] Runes = { "RuneFire", "RuneIce", "RuneWind", "RuneEarth", "RuneVoid", "RuneLight" };
        private static readonly string[] RuneNames = { "불꽃", "얼음", "바람", "대지", "심연", "빛" };
        private static readonly string[] RuneEffects = { "타워 피해 +1", "타워 사거리 +0.18", "공격 간격 -4%",
            "시작 골드 +25", "영웅 피해 +1", "시작 코어 체력 +2" };
        private static readonly string[] BoosterNames = { "추가 골드", "빙결 폭탄", "운석" };
        private static readonly string[] BoosterArt = { "CoinPouch", "FrostShot", "Meteor" };
        private static readonly int[] BoosterCost = { 90, 120, 150 };
        private int _mail, _rune, _skin, _tech;
        private bool _chestReveal;
        private float _openedAt;
        private string _nicknameDraft;
        private string _nicknameMessage;
        private TouchScreenKeyboard _nicknameKeyboard;
        private bool _focusNickname;
        private WorldPanel _inventoryReturn;
        private WorldPanel _inventorySection;

        private void OpenInventory(WorldPanel returnTo)
        {
            if (_inventorySection == WorldPanel.None || _inventorySection != returnTo)
                _inventoryReturn = returnTo;
            _inventorySection = WorldPanel.None;
            _worldPanel = WorldPanel.Inventory;
            _armoryMessage = null;
        }

        private string CurrentHeroArt() => _armory.SelectedHero == HeroId.Leona
            ? Skins[_armory.Skin] : HeroArt[(int)_armory.SelectedHero];

        private void DrawServicePanel(BattleLayout hud)
        {
            var frame = new Rect(hud.Width * .5f - 345f, hud.Height * .5f - 203f, 690f, 406f);
            WorldFrame(frame);
            int tab = System.Array.IndexOf(ServiceTabs, _worldPanel);
            string title = _worldPanel == WorldPanel.Prep ? $"스테이지 {_selectedStage + 1} 전투 준비" :
                _worldPanel == WorldPanel.Leaderboard ? "명예의 전당" : tab >= 0 ? ServiceNames[tab] : "메뉴";
            var header = new Rect(frame.x + 106f, frame.y + 8f, 284f, 44f);
            TitlePlaque(header, title);
            DrawWallet(frame.xMax - 242f, frame.y + 14f);
            if (WorldButton(new Rect(frame.x + 19f, frame.y + 14f, 75f, 36f), "뒤로"))
            {
                if (_worldPanel == WorldPanel.Profile) EndNicknameEdit();
                if (_worldPanel == _inventorySection)
                {
                    OpenInventory(_worldPanel);
                    return;
                }
                _worldPanel = _worldPanel == WorldPanel.Inventory ? _inventoryReturn :
                    _worldPanel is WorldPanel.Services or WorldPanel.Missions or WorldPanel.Prep
                    ? WorldPanel.None : WorldPanel.Services;
                _armoryMessage = null;
                return;
            }
            if (WorldButton(new Rect(frame.xMax - 47f, frame.y + 14f, 31f, 34f), "X"))
            {
                if (_worldPanel == WorldPanel.Profile) EndNicknameEdit();
                _inventorySection = WorldPanel.None;
                _worldPanel = WorldPanel.None;
                return;
            }
            Rect body = new(frame.x + 22f, frame.y + 61f, 646f, 315f);
            switch (_worldPanel)
            {
                case WorldPanel.Missions: DrawQuests(body); break;
                case WorldPanel.Mail: DrawMail(body); break;
                case WorldPanel.Profile: DrawProfile(body); break;
                case WorldPanel.Prep: DrawPreparation(body); break;
                case WorldPanel.Patrol: DrawPatrol(body); break;
                case WorldPanel.Runes: DrawRunes(body); break;
                case WorldPanel.Treasure: DrawTreasure(body); break;
                case WorldPanel.Skins: DrawSkins(body); break;
                case WorldPanel.Achievements: DrawAchievements(body); break;
                case WorldPanel.Forge: DrawForge(body); break;
                case WorldPanel.Tech: DrawTech(body); break;
                case WorldPanel.SeasonPass: DrawSeasonPass(body); break;
                case WorldPanel.Leaderboard: DrawLeaderboard(body); break;
                case WorldPanel.Inventory: DrawInventory(body); break;
                default: DrawServiceIndex(body); break;
            }
            if (!string.IsNullOrEmpty(_armoryMessage))
            {
                Rect notice = new(frame.center.x - 176f, frame.yMax - 26f, 352f, 21f);
                Panel(notice, Ink, Rim);
                Label(Inset(notice, 3f), _armoryMessage, _center, Gold);
            }
        }

        private void DrawSeasonPass(Rect body)
        {
            const float first = 90f, stepWidth = 91f;
            int stars = _armory.TotalStars;
            int max = ArmoryProfile.SeasonStarGoal(ArmoryProfile.SeasonMilestoneCount - 1, true);
            Label(new Rect(body.x, body.y + 2f, body.width, 27f), $"캠페인 별 {stars}개", _center, Gold);
            var track = new Rect(body.x + first, body.y + 146f, 544f, 26f);
            Progress(track, stars, max);
            for (int row = 0; row < 2; row++)
            {
                bool bonus = row == 1;
                var lane = new Rect(body.x, body.y + (bonus ? 179f : 33f), body.width, 106f);
                Image(lane, "CampaignParchment", bonus ? new Color(.78f, .69f, 1f) : Color.white, ScaleMode.StretchToFill);
                var caption = new Rect(lane.x + 5f, lane.y + 33f, 78f, 35f);
                Panel(caption, Ink, Rim);
                Label(caption, bonus ? "별빛 보상" : "기본 보상", _center, Cream);
                for (int step = 0; step < ArmoryProfile.SeasonMilestoneCount; step++)
                    DrawSeasonReward(new Rect(lane.x + first + step * stepWidth, lane.y + 4f, 84f, 98f), step, bonus, stars);
            }
        }

        private void DrawSeasonReward(Rect rect, int step, bool bonus, int stars)
        {
            int goal = ArmoryProfile.SeasonStarGoal(step, bonus);
            bool claimed = _armory.SeasonRewardClaimed(step, bonus);
            bool available = !claimed && stars >= goal;
            PaintedCard(rect, bonus ? new Color(.32f, .23f, .53f) : new Color(.50f, .36f, .18f), available);
            Image(new Rect(rect.x + 23f, rect.y + 6f, 38f, 37f), bonus ? "Gem" : "CoinPouch",
                claimed || available ? Color.white : Rim);
            Label(new Rect(rect.x + 3f, rect.y + 45f, rect.width - 6f, 17f),
                $"+{ArmoryProfile.SeasonRewardAmount(step, bonus)}", _center, Gold);
            if (WorldButton(new Rect(rect.x + 3f, rect.y + 64f, rect.width - 6f, 28f),
                claimed ? "받음" : available ? "보상 받기" : $"별 {goal}개", available, available) &&
                _armory.ClaimSeasonReward(step, bonus))
                _sound.Effect();
        }

        private void DrawServiceIndex(Rect body)
        {
            for (int i = 0; i < ServiceTabs.Length; i++)
            {
                bool daily = ServiceTabs[i] == WorldPanel.Daily && _armory.Notices && _armory.CanClaimDaily;
                if (!ServiceTile(ServiceTileRect(body, i), ServiceNames[i], ServiceArt[i], daily)) continue;
                if (ServiceTabs[i] == WorldPanel.Inventory)
                {
                    OpenInventory(WorldPanel.Services);
                    return;
                }
                _worldPanel = ServiceTabs[i];
                _armoryMessage = null;
                _chestReveal = false;
                if (_worldPanel == WorldPanel.Leaderboard) _rankPage = 0;
                return;
            }

            if (ServiceTile(ServiceTileRect(body, ServiceTabs.Length), "화면 캡처", "TrainingScroll", enabled: !_capturePending))
            {
                _worldPanel = WorldPanel.None;
                RequestCapture();
            }
            else if (ServiceTile(ServiceTileRect(body, ServiceTabs.Length + 1), "스플래시 보기", "StageMedal"))
            {
                _worldPanel = WorldPanel.None;
                ShowLaunchSplash();
            }
        }

        private static Rect ServiceTileRect(Rect body, int index) =>
            new(body.x + index % 6 * 108f, body.y + index / 6 * 103f, 101f, 94f);

        private bool ServiceTile(Rect card, string name, string art, bool highlighted = false, bool enabled = true)
        {
            PaintedCard(card, new Color(.38f, .25f, .18f), highlighted);
            Image(new Rect(card.x + 16f, card.y + 6f, 69f, 59f), art, enabled ? Color.white : Rim);
            Label(new Rect(card.x + 4f, card.yMax - 27f, card.width - 8f, 22f), name, _center, Cream);
            return Hit(card, enabled);
        }

        private void Progress(Rect rect, int value, int max)
        {
            Panel(rect, Ink, Rim);
            Rect fill = Inset(rect, 3f);
            fill.width *= Mathf.Clamp01((float)value / max);
            Fill(fill, new Color(.12f, .67f, .76f), 4f);
            Label(rect, $"{Mathf.Min(value, max)}/{max}", _center, Cream);
        }

        private void DrawQuests(Rect body)
        {
            string[] titles = { "침식체 30마리 처치", "타워 3회 강화", "스테이지 2회 완료" };
            string[] art = { "CrossedSwords", "UpgradeCoin", "StageMedal" };
            Progress(new Rect(body.x + 40f, body.y + 1f, 447f, 31f), _armory.QuestScore, 100);
            if (WorldButton(new Rect(body.x + 499f, body.y, 139f, 34f), "상자 받기", true,
                _armory.QuestScore == 100 && !_armory.QuestClaimed(3)) && _armory.ClaimQuestChest())
                _worldPanel = WorldPanel.Treasure;
            for (int i = 0; i < titles.Length; i++)
            {
                var row = new Rect(body.x + 14f, body.y + 45f + i * 84f, 618f, 78f);
                Panel(row, new Color(.69f, .49f, .27f), Gold);
                Image(new Rect(row.x + 10f, row.y + 8f, 62f, 62f), art[i], Color.white);
                Label(new Rect(row.x + 82f, row.y + 6f, 350f, 25f), titles[i], _body, Ink);
                int count = _armory.QuestCount(i);
                Progress(new Rect(row.x + 82f, row.y + 36f, 302f, 28f), count, ArmoryProfile.QuestTargets[i]);
                var button = new Rect(row.xMax - 129f, row.y + 19f, 117f, 40f);
                bool claimed = _armory.QuestClaimed(i);
                bool ready = count >= ArmoryProfile.QuestTargets[i];
                Label(new Rect(row.x + 389f, row.y + 15f, 91f, 47f), $"{60 + i * 20}골드\n룬 조각 1개", _body, Ink);
                if (WorldButton(button, claimed ? "수령 완료" : ready ? "보상 받기" : "이동", ready, !claimed))
                {
                    if (ready) _armory.ClaimQuest(i);
                    else _worldPanel = i == 1 ? WorldPanel.Towers : WorldPanel.None;
                }
            }
        }

        private void DrawMail(Rect body)
        {
            string[] titles = { "수호대 환영 선물", "스테이지 10개 완료 보상", "스테이지 100개 완료 보상" };
            for (int i = 0; i < titles.Length; i++)
            {
                var row = new Rect(body.x + 8f, body.y + i * 97f, 251f, 88f);
                Panel(row, new Color(.51f, .33f, .18f), i == _mail ? Gold : Rim);
                Image(new Rect(row.x + 7f, row.y + 10f, 61f, 61f), i == 0 ? "Mail" : "RoyalChest", Color.white);
                Label(new Rect(row.x + 74f, row.y + 9f, 170f, 24f), titles[i], _body, Cream);
                string state = !_armory.MailAvailable(i) ? "조건 미달" : _armory.MailClaimed(i) ? "수령 완료" : "수령 가능";
                Label(new Rect(row.x + 74f, row.y + 40f, 160f, 31f), state, _body, Gold);
                if (Hit(row, true)) _mail = i;
            }
            var letter = new Rect(body.x + 274f, body.y, 366f, 288f);
            Panel(letter, new Color(.76f, .56f, .32f), Gold);
            Label(new Rect(letter.x + 13f, letter.y + 9f, 340f, 38f), titles[_mail], _center, Ink);
            string message = _mail == 0 ? "별빛 수호대에 오신 것을 환영합니다." :
                _mail == 1 ? "스테이지 10개를 완료했습니다. 첨부된 보상을 받아 가세요." : "모든 스테이지를 완료했습니다. 축하 선물을 받아 가세요.";
            Label(new Rect(letter.x + 19f, letter.y + 55f, 330f, 53f), message, _body, Ink);
            RewardCard(new Rect(letter.x + 28f, letter.y + 110f, 91f, 91f), "Coin", ArmoryProfile.MailGold(_mail).ToString());
            RewardCard(new Rect(letter.x + 136f, letter.y + 110f, 91f, 91f), "Gem", ArmoryProfile.MailGems(_mail).ToString());
            if (_mail == 2) RewardCard(new Rect(letter.x + 243f, letter.y + 110f, 91f, 91f), "RoyalChest", "2");
            if (WorldButton(new Rect(letter.x + 89f, letter.yMax - 62f, 188f, 46f),
                _armory.MailClaimed(_mail) ? "수령 완료" : "첨부된 보상 받기", true,
                _armory.MailAvailable(_mail) && !_armory.MailClaimed(_mail))) _armory.ClaimMail(_mail);
        }

        private void DrawProfile(Rect body)
        {
            var left = new Rect(body.x + 8f, body.y, 309f, 298f);
            var right = new Rect(body.x + 330f, body.y, 309f, 298f);
            Panel(left, Ink, Gold);
            Panel(right, Ink, Gold);
            Image(new Rect(left.x + 8f, left.y + 3f, 103f, 108f), CurrentHeroArt(), Color.white);
            DrawNickname(left);
            ProfileStat(left, 116f, "GoldStar", $"획득한 별 · {_armory.TotalStars}개");
            ProfileStat(left, 158f, "CrossedSwords", $"처치한 적 · {_armory.TotalKills}마리");
            ProfileStat(left, 200f, "StageMedal", $"최고 기록 · 웨이브 {_armory.HighestWave}");
            ProfileStat(left, 242f, "Trophy", $"완료한 스테이지 · {_armory.StagesCleared}/{Campaign.Stages.Length}");
            if (Setting(right, 20f, "배경 음악", _armory.Music))
                SaveSettings(!_armory.Music, _armory.Effects, _armory.Notices, _armory.LowEffects);
            if (Setting(right, 73f, "효과음", _armory.Effects))
                SaveSettings(_armory.Music, !_armory.Effects, _armory.Notices, _armory.LowEffects);
            if (Setting(right, 126f, "출석 알림", _armory.Notices))
                SaveSettings(_armory.Music, _armory.Effects, !_armory.Notices, _armory.LowEffects);
            if (Setting(right, 179f, "간소화된 그래픽", _armory.LowEffects))
                SaveSettings(_armory.Music, _armory.Effects, _armory.Notices, !_armory.LowEffects);
            if (Setting(right, 232f, "웨이브 자동 시작", _armory.AutoWave)) _armory.ToggleAutoWave();
        }

        private void DrawNickname(Rect panel)
        {
            var name = new Rect(panel.x + 112f, panel.y + 27f, 182f, 29f);
            var action = new Rect(name.x, name.yMax + 4f, 182f, 28f);
            bool inlineEdit = _nicknameDraft != null && _nicknameKeyboard == null;
            if (inlineEdit)
            {
                if (Event.current.type == EventType.KeyDown && string.IsNullOrEmpty(Input.compositionString) &&
                    Event.current.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
                {
                    Event.current.Use();
                    SaveNickname(_nicknameDraft);
                    return;
                }

                GUI.SetNextControlName("ProfileNickname");
                var input = new GUIStyle(GUI.skin.textField) { font = _font, fontSize = 15 };
                _nicknameDraft = GUI.TextField(name, _nicknameDraft, input);
                if (_focusNickname && Event.current.type == EventType.Repaint)
                {
                    GUI.FocusControl("ProfileNickname");
                    _focusNickname = false;
                }
                if (WorldButton(new Rect(action.x, action.y, 88f, action.height), "저장", true))
                    SaveNickname(_nicknameDraft);
                if (WorldButton(new Rect(action.x + 94f, action.y, 88f, action.height), "취소"))
                    EndNicknameEdit();
            }
            else
            {
                Panel(name, new Color(.026f, .06f, .055f), Rim);
                Label(Inset(name, 5f), _armory.Nickname, _center, Cream);
                if (WorldButton(action, "닉네임 변경", enabled: _nicknameKeyboard == null))
                    BeginNicknameEdit();
            }

            if (!string.IsNullOrEmpty(_nicknameMessage))
                Label(new Rect(name.x, action.yMax + 1f, name.width, 18f), _nicknameMessage, _center, Gold);
        }

        private void BeginNicknameEdit()
        {
            _nicknameMessage = null;
            _nicknameDraft = _armory.Nickname;
            if (TouchScreenKeyboard.isSupported)
            {
                TouchScreenKeyboard.hideInput = false;
                _nicknameKeyboard = TouchScreenKeyboard.Open(_nicknameDraft, TouchScreenKeyboardType.Default,
                    false, false, false, false, "닉네임");
            }
            _focusNickname = _nicknameKeyboard == null;
        }

        private bool PollNicknameKeyboard()
        {
            if (_nicknameKeyboard == null) return false;
            switch (_nicknameKeyboard.status)
            {
                case TouchScreenKeyboard.Status.Done:
                    SaveNickname(_nicknameKeyboard.text);
                    break;
                case TouchScreenKeyboard.Status.Canceled:
                case TouchScreenKeyboard.Status.LostFocus:
                    EndNicknameEdit();
                    break;
            }
            return true;
        }

        private void SaveNickname(string text)
        {
            bool saved = _armory.TryRename(text);
            EndNicknameEdit();
            _nicknameMessage = saved ? "닉네임을 변경했습니다." : $"닉네임은 1~{ArmoryProfile.NicknameLimit}자로 입력해 주세요.";
        }

        private void EndNicknameEdit()
        {
            if (_nicknameKeyboard != null) _nicknameKeyboard.active = false;
            _nicknameKeyboard = null;
            _nicknameDraft = null;
            _nicknameMessage = null;
            _focusNickname = false;
        }

        private bool Setting(Rect box, float offset, string label, bool enabled)
        {
            var row = new Rect(box.x + 13f, box.y + offset, box.width - 26f, 43f);
            Panel(row, new Color(.38f, .25f, .16f), Rim);
            Label(new Rect(row.x + 12f, row.y + 2f, row.width - 106f, 39f), label, _body, Cream);
            return WorldButton(new Rect(row.xMax - 84f, row.y + 4f, 75f, 35f), enabled ? "켜짐" : "꺼짐", enabled);
        }

        private void ProfileStat(Rect panel, float y, string art, string text)
        {
            Image(new Rect(panel.x + 16f, panel.y + y, 29f, 29f), art, Color.white);
            Label(new Rect(panel.x + 56f, panel.y + y, 237f, 30f), text, _body, Cream);
        }

        private void SaveSettings(bool music, bool effects, bool notices, bool low)
        {
            _armory.UpdateSettings(music, effects, notices, low);
            _sound.ApplySettings();
        }

        private void RewardCard(Rect rect, string art, string text)
        {
            Panel(rect, Ink, Gold);
            Image(new Rect(rect.x + 7f, rect.y + 5f, rect.width - 14f, rect.height - 27f), art, Color.white);
            Label(new Rect(rect.x, rect.yMax - 25f, rect.width, 23f), text, _center, Cream);
        }
    }
}
