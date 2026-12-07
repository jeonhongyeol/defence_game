using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly WorldPanel[] ServiceTabs =
        {
            WorldPanel.Missions, WorldPanel.Mail, WorldPanel.Profile, WorldPanel.Patrol, WorldPanel.Runes,
            WorldPanel.Treasure, WorldPanel.Skins, WorldPanel.Achievements, WorldPanel.Forge, WorldPanel.Tech, WorldPanel.Bestiary
        };

        private static readonly string[] ServiceNames =
        {
            "일일 퀘스트", "우편함", "프로필", "순찰 보상", "별빛 룬", "보물 상자", "영웅 스킨", "업적", "대장간", "타워 연구", "침식체 도감"
        };
        private static readonly string[] ServiceArt =
        {
            "QuestScroll", "Mail", "Leona", "PatrolClock", "RuneVoid", "RoyalChest",
            "LeonaElite", "Trophy", "Anvil", "TechStone", "SwampSlime"
        };
        private static readonly string[] Skins = { "Leona", "LeonaElite", "LeonaShadow", "LeonaSummer" };
        private static readonly string[] SkinNames = { "새벽 기사", "황금 기사", "그림자 기사", "여름 수호자" };
        private static readonly string[] Runes = { "RuneFire", "RuneIce", "RuneWind", "RuneEarth", "RuneVoid", "RuneLight" };
        private static readonly string[] RuneNames = { "불꽃", "얼음", "바람", "대지", "심연", "빛" };
        private static readonly string[] RuneEffects = { "타워 피해 +1", "타워 사거리 +0.18", "공격 간격 -4%",
            "시작 골드 +25", "영웅 피해 +1", "시작 코어 +2" };
        private static readonly string[] BoosterNames = { "추가 골드", "빙결 폭탄", "운석" };
        private static readonly string[] BoosterArt = { "CoinPouch", "FrostShot", "Meteor" };
        private static readonly int[] BoosterCost = { 90, 120, 150 };
        private int _mail, _rune, _skin, _tech;
        private bool _chestReveal;
        private float _openedAt;
        private string _nicknameDraft;

        private string CurrentHeroArt() => _armory.SelectedHero == HeroId.Leona
            ? Skins[_armory.Skin] : HeroArt[(int)_armory.SelectedHero];

        private void DrawServicePanel(BattleLayout hud)
        {
            var frame = new Rect(hud.Width * .5f - 345f, hud.Height * .5f - 203f, 690f, 406f);
            WorldFrame(frame);
            int tab = System.Array.IndexOf(ServiceTabs, _worldPanel);
            string title = _worldPanel == WorldPanel.Prep ? $"스테이지 {_selectedStage + 1} 준비" :
                _worldPanel == WorldPanel.Leaderboard ? "명예의 전당" : tab >= 0 ? ServiceNames[tab] : "작전 본부";
            var header = new Rect(frame.x + 106f, frame.y + 8f, 284f, 44f);
            Image(header, "ArmoryPlaque", Color.white, ScaleMode.StretchToFill);
            Label(Inset(header, 10f), title, _title, Gold);
            DrawWallet(frame.xMax - 242f, frame.y + 14f);
            if (WorldButton(new Rect(frame.x + 19f, frame.y + 14f, 75f, 36f), "뒤로"))
            {
                _worldPanel = _worldPanel is WorldPanel.Services or WorldPanel.Missions or WorldPanel.Prep
                    ? WorldPanel.None : WorldPanel.Services;
                return;
            }
            if (WorldButton(new Rect(frame.xMax - 47f, frame.y + 14f, 31f, 34f), "X"))
            {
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
                case WorldPanel.Leaderboard: DrawLeaderboard(body); break;
                default: DrawServiceIndex(body); break;
            }
            if (!string.IsNullOrEmpty(_armoryMessage))
            {
                Rect notice = new(frame.center.x - 176f, frame.yMax - 26f, 352f, 21f);
                Panel(notice, Ink, Rim);
                Label(Inset(notice, 3f), _armoryMessage, _center, Gold);
            }
        }

        private void DrawServiceIndex(Rect body)
        {
            for (int i = 0; i < ServiceTabs.Length; i++)
            {
                var card = new Rect(body.x + i % 6 * 108f, body.y + i / 6 * 151f, 101f, 142f);
                Panel(card, new Color(.34f, .22f, .14f), Gold);
                Image(new Rect(card.x + 9f, card.y + 10f, 83f, 96f), ServiceArt[i], Color.white);
                Label(new Rect(card.x, card.yMax - 31f, card.width, 26f), ServiceNames[i], _center, Cream);
                if (!Hit(card, true)) continue;
                _worldPanel = ServiceTabs[i];
                _armoryMessage = null;
                _nicknameDraft = null;
                _chestReveal = false;
            }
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
            string[] titles = { "침식체 30마리 처치", "타워 3회 강화", "스테이지 2회 승리" };
            string[] art = { "CrossedSwords", "UpgradeCoin", "StageMedal" };
            Progress(new Rect(body.x + 40f, body.y + 1f, 447f, 31f), _armory.QuestScore, 100);
            if (WorldButton(new Rect(body.x + 499f, body.y, 139f, 34f), "상자 수령", true,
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
                Label(new Rect(row.x + 389f, row.y + 15f, 91f, 47f), $"골드 {60 + i * 20}\n룬 조각 1", _body, Ink);
                if (WorldButton(button, claimed ? "수령 완료" : ready ? "수령" : "이동", ready, !claimed))
                {
                    if (ready) _armory.ClaimQuest(i);
                    else _worldPanel = i == 1 ? WorldPanel.Towers : WorldPanel.None;
                }
            }
        }

        private void DrawMail(Rect body)
        {
            string[] titles = { "수호대 환영 선물", "열 번째 전투 보상", "백 번째 전투 보상" };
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
                _mail == 1 ? "열 개 스테이지를 방어한 수호대에 보냅니다." : "백 개 스테이지를 완료한 수호대에 보냅니다.";
            Label(new Rect(letter.x + 19f, letter.y + 55f, 330f, 53f), message, _body, Ink);
            RewardCard(new Rect(letter.x + 28f, letter.y + 110f, 91f, 91f), "Coin", ArmoryProfile.MailGold(_mail).ToString());
            RewardCard(new Rect(letter.x + 136f, letter.y + 110f, 91f, 91f), "Gem", ArmoryProfile.MailGems(_mail).ToString());
            if (_mail == 2) RewardCard(new Rect(letter.x + 243f, letter.y + 110f, 91f, 91f), "RoyalChest", "2");
            if (WorldButton(new Rect(letter.x + 89f, letter.yMax - 62f, 188f, 46f),
                _armory.MailClaimed(_mail) ? "수령 완료" : "첨부 보상 받기", true,
                _armory.MailAvailable(_mail) && !_armory.MailClaimed(_mail))) _armory.ClaimMail(_mail);
        }

        private void DrawProfile(Rect body)
        {
            var left = new Rect(body.x + 8f, body.y, 309f, 298f);
            var right = new Rect(body.x + 330f, body.y, 309f, 298f);
            Panel(left, Ink, Gold);
            Panel(right, Ink, Gold);
            Image(new Rect(left.x + 8f, left.y + 3f, 103f, 108f), CurrentHeroArt(), Color.white);
            _nicknameDraft ??= _armory.Nickname;
            var input = new GUIStyle(GUI.skin.textField) { font = _font, fontSize = 15 };
            _nicknameDraft = GUI.TextField(new Rect(left.x + 112f, left.y + 28f, 179f, 30f), _nicknameDraft, 18, input);
            if (WorldButton(new Rect(left.x + 123f, left.y + 64f, 160f, 30f), "이름 저장"))
                SaveSettings(_armory.Music, _armory.Effects, _armory.Notices, _armory.LowEffects);
            ProfileStat(left, 116f, "GoldStar", $"획득한 별  {_armory.TotalStars}");
            ProfileStat(left, 158f, "CrossedSwords", $"처치한 적  {_armory.TotalKills}");
            ProfileStat(left, 200f, "StageMedal", $"최고 웨이브  {_armory.HighestWave}");
            ProfileStat(left, 242f, "Trophy", $"클리어  {_armory.StagesCleared}/100");
            if (Setting(right, 20f, "배경 음악", _armory.Music))
                SaveSettings(!_armory.Music, _armory.Effects, _armory.Notices, _armory.LowEffects);
            if (Setting(right, 73f, "효과음", _armory.Effects))
                SaveSettings(_armory.Music, !_armory.Effects, _armory.Notices, _armory.LowEffects);
            if (Setting(right, 126f, "출석 알림", _armory.Notices))
                SaveSettings(_armory.Music, _armory.Effects, !_armory.Notices, _armory.LowEffects);
            if (Setting(right, 179f, "그래픽 간소화", _armory.LowEffects))
                SaveSettings(_armory.Music, _armory.Effects, _armory.Notices, !_armory.LowEffects);
            if (Setting(right, 232f, "자동 웨이브", _armory.AutoWave)) _armory.ToggleAutoWave();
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
            _armory.UpdateProfile(_nicknameDraft ?? _armory.Nickname, music, effects, notices, low);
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
