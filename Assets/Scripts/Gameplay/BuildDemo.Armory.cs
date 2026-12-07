using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly string[] EliteTowers = { "ArcherElite", "CannonElite", "IceElite", "WizardElite" };
        private static readonly string[] TowerTraits = { "관통 화살", "범위 포격", "빙결로 이동 속도 감소", "은신 탐지" };
        private static readonly string[] HeroTraits = { "화염 공격과 타워 공격 속도 강화", "장거리 저격과 화살비", "충격파와 전투 골드 지원", "범위 둔화와 적 이동 정지" };
        private int _armoryTower;
        private string _armoryMessage;

        private int TowerDamage(int type) => (type == 1 ? 5 : 3) + _armory.Rank(type) - 1 + _armory.RuneBonus(0);
        private float EffectiveRange(int type) => TowerRanges[type] + _armory.RuneBonus(1) * .18f +
            (type == 0 ? _armory.ResearchRank(0) * .2f : 0f);

        private string ArmoryTowerArt(int type) => _armory.Rank(type) >= 3 ? EliteTowers[type] : TowerArtwork[type];

        private void DrawWallet(float x, float y)
        {
            DrawStat(new Rect(x, y, 91f, 32f), "Coin", _armory.Gold.ToString(), Gold);
            DrawStat(new Rect(x + 97f, y, 91f, 32f), "Gem", _armory.Gems.ToString(), new Color(.48f, .89f, 1f));
        }

        private void DrawArmoryPanel(BattleLayout hud)
        {
            if (_worldPanel is WorldPanel.Towers or WorldPanel.Shop ||
                (_worldPanel == WorldPanel.Summon && _summonPage == SummonPage.Roster))
            {
                DrawArmoryShowcase(hud);
                return;
            }

            var frame = new Rect(hud.Width * .5f - 355f, hud.Height * .5f - 208f, 710f, 416f);
            WorldFrame(frame);
            var heading = new Rect(frame.x + 13f, frame.y + 8f, 270f, 46f);
            string title = _worldPanel switch
            {
                WorldPanel.Summon => "별빛 소환",
                _ => "침식체 도감"
            };
            TitlePlaque(heading, title);
            DrawWallet(frame.xMax - 249f, frame.y + 14f);
            if (WorldButton(new Rect(frame.xMax - 52f, frame.y + 12f, 35f, 36f), "X"))
            {
                _worldPanel = _returnToPrep ? WorldPanel.Prep : WorldPanel.None;
                _returnToPrep = false;
                return;
            }

            Rect content = new(frame.x + 22f, frame.y + 62f, frame.width - 44f, 300f);
            switch (_worldPanel)
            {
                case WorldPanel.Summon: DrawSummon(content); break;
                case WorldPanel.Bestiary: DrawBestiary(content); break;
            }

            if (!string.IsNullOrEmpty(_armoryMessage))
                Label(new Rect(content.x, frame.yMax - 45f, content.width, 27f), _armoryMessage, _center, Gold);
        }

        private void DrawArmoryShowcase(BattleLayout hud)
        {
            float x = hud.Width * .5f;
            float y = (hud.Height - 440f) * .5f;
            string scenery = _worldPanel == WorldPanel.Towers ? "TowerCourtyard" :
                _worldPanel == WorldPanel.Shop ? "MerchantQuarter" : "HeroCourtyard";
            if (Event.current.type == EventType.Repaint)
            {
                Matrix4x4 previous = GUI.matrix;
                GUI.matrix = Matrix4x4.identity;
                var screen = new Rect(0f, 0f, Screen.width, Screen.height);
                Image(screen, scenery, Color.white, ScaleMode.ScaleAndCrop);
                Fill(screen, new Color(.028f, .041f, .082f, .21f), 0f);
                GUI.matrix = previous;
            }

            string title = _worldPanel == WorldPanel.Towers ? "TOWERS" :
                _worldPanel == WorldPanel.Shop ? "SHOP" : "HEROES";
            TitlePlaque(new Rect(x - 149f, y + 6f, 298f, 51f), title, "ShowcaseTitle");
            DrawWallet(x - 94f, y + 58f);
            if (WorldButton(new Rect(hud.Width - 53f, y + 8f, 43f, 43f), "×", true, style: _title))
            {
                _worldPanel = _returnToPrep ? WorldPanel.Prep : WorldPanel.None;
                _returnToPrep = false;
                _armoryMessage = null;
                return;
            }

            var body = new Rect(x - 353f, y + 102f, 706f, 265f);
            switch (_worldPanel)
            {
                case WorldPanel.Towers: DrawTowerArmory(body); break;
                case WorldPanel.Shop: DrawShop(body); break;
                default: DrawSummonRoster(body); break;
            }

            if (_worldPanel is WorldPanel.Towers or WorldPanel.Shop ||
                (_worldPanel == WorldPanel.Summon && _summonPage == SummonPage.Roster))
            {
                if (!string.IsNullOrEmpty(_armoryMessage))
                {
                    var notice = new Rect(x - 152f, y + 369f, 304f, 15f);
                    Panel(notice, Ink, Rim);
                    Label(Inset(notice, 2f), _armoryMessage, _center, Gold);
                }
                if (!_returnToPrep) DrawArmoryTabs(hud, 392f + y);
            }
        }

        private void DrawTowerArmory(Rect frame)
        {
            var loadout = new Rect(frame.x, frame.y, 432f, 88f);
            Image(loadout, "CampaignParchment", Color.white, ScaleMode.StretchToFill);
            var loadoutTitle = new Rect(loadout.center.x - 73f, loadout.y - 12f, 146f, 27f);
            Image(loadoutTitle, "CampaignPlaque", Color.white, ScaleMode.StretchToFill);
            Label(loadoutTitle, "전투 편성", _center, Cream);

            int slot = 0;
            for (int i = 0; i < TowerTypes.Length; i++)
            {
                if (!_armory.IsEquipped(i)) continue;
                Rect card = new(loadout.x + 32f + slot++ * 94f, loadout.y + 20f, 85f, 54f);
                PaintedCard(card, TowerColors[i], i == _armoryTower);
                Image(Inset(card, 4f), ArmoryTowerArt(i), Color.white);
                if (Hit(card, true))
                {
                    _armoryTower = i;
                    _armoryMessage = null;
                }
            }
            while (slot < TowerTypes.Length)
            {
                Rect card = new(loadout.x + 32f + slot++ * 94f, loadout.y + 20f, 85f, 54f);
                Panel(card, new Color(.32f, .21f, .12f), Gold);
                Label(card, "+", _heading, Cream);
            }

            for (int i = 0; i < TowerTypes.Length; i++)
            {
                var card = new Rect(frame.x + 2f + i * 109f, frame.y + 99f, 101f, 164f);
                IllustratedTile(card, TowerColors[i], ArmoryTowerArt(i), i == _armoryTower, top: 28f, bottom: 47f);
                var name = new Rect(card.x + 5f, card.y + 5f, card.width - 10f, 23f);
                Fill(name, Ink, 4f);
                Label(name, TowerNames[i], _center, Cream);
                var rank = new Rect(card.x + 5f, card.yMax - 45f, card.width - 10f, 23f);
                Fill(rank, Ink, 4f);
                Label(rank, $"Lv.{_armory.Rank(i)}", _center, Gold);
                Label(new Rect(card.x + 5f, card.yMax - 20f, card.width - 10f, 16f),
                    _armory.IsEquipped(i) ? "편성 중" : "대기", _center, Cream);
                if (Hit(card, true))
                {
                    _armoryTower = i;
                    _armoryMessage = null;
                }
            }

            int selected = _armoryTower;
            int level = _armory.Rank(selected);
            var preview = new Rect(frame.xMax - 257f, frame.y, 257f, 216f);
            WorldFrame(preview);
            TitlePlaque(new Rect(preview.x + 13f, preview.y - 11f, preview.width - 26f, 34f), TowerNames[selected]);
            Image(new Rect(preview.x + 26f, preview.y + 20f, 205f, 150f), "Glow",
                new Color(1f, .72f, .32f, .60f), ScaleMode.StretchToFill);
            Image(new Rect(preview.x + 45f, preview.y + 104f, 167f, 45f), "ShowcasePedestal", Color.white);
            Image(new Rect(preview.x + 36f, preview.y + 22f, 185f, 119f), ArmoryTowerArt(selected), Color.white);
            var stats = new Rect(preview.x + 14f, preview.y + 154f, preview.width - 28f, 47f);
            Panel(stats, Ink, Rim);
            Label(new Rect(stats.x + 4f, stats.y + 3f, stats.width - 8f, 20f),
                $"Lv.{level}  ·  피해 {TowerDamage(selected)}  ·  사거리 {EffectiveRange(selected):0.0}", _center, Gold);
            Label(new Rect(stats.x + 4f, stats.y + 24f, stats.width - 8f, 20f), TowerTraits[selected], _center, Cream);

            string upgrade = level == ArmoryProfile.MaxTowerRank ? "최대 레벨" :
                _armory.Manuals > 0 ? "강화 · 교본 1장" : $"강화 · {_armory.UpgradeCost(selected)}골드";
            if (WorldButton(new Rect(preview.x, preview.yMax + 7f, 129f, 41f), upgrade, true, level < ArmoryProfile.MaxTowerRank, art: "ActionGreen"))
                _armoryMessage = _armory.Upgrade(selected) ? "타워를 강화했습니다." : "골드가 부족합니다.";
            if (WorldButton(new Rect(preview.xMax - 120f, preview.yMax + 7f, 120f, 41f),
                _armory.IsEquipped(selected) ? "편성 해제" : "편성 추가", enabled: _armory.CanToggleTower(selected)))
                _armory.ToggleTower(selected);
        }

        private void IllustratedTile(Rect rect, Color color, string art, bool selected = false, bool available = true,
            float top = 14f, float bottom = 19f, bool portrait = false)
        {
            PaintedCard(rect, color, selected);
            Rect field = Inset(rect, 5f);
            Image(field, "Glow", new Color(color.r, color.g, color.b, .85f), ScaleMode.StretchToFill);
            var artwork = new Rect(rect.x + 7f, rect.y + top, rect.width - 14f, rect.height - top - bottom);
            Color tint = available ? Color.white : new Color(.48f, .50f, .57f);
            if (!portrait)
                Image(artwork, art, tint);
            else if (Event.current.type == EventType.Repaint)
            {
                Texture2D texture = _art.Texture(art);
                const float height = .63f;
                float width = Mathf.Min(1f, height * artwork.width * texture.height / (artwork.height * texture.width));
                Color previous = GUI.color;
                GUI.color = tint;
                GUI.DrawTextureWithTexCoords(artwork, texture, new Rect((1f - width) * .5f, .36f, width, height));
                GUI.color = previous;
            }
        }
    }
}
