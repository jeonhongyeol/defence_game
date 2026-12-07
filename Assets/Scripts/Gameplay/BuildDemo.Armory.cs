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
            var frame = new Rect(hud.Width * .5f - 355f, hud.Height * .5f - 208f, 710f, 416f);
            WorldFrame(frame);
            var heading = new Rect(frame.x + 13f, frame.y + 8f, 270f, 46f);
            string title = _worldPanel switch
            {
                WorldPanel.Towers => "타워 편성",
                WorldPanel.Shop => "상점",
                WorldPanel.Summon => _summonPage == SummonPage.Roster ? "영웅" : "별빛 소환",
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
                case WorldPanel.Towers: DrawTowerArmory(content); break;
                case WorldPanel.Shop: DrawShop(content); break;
                case WorldPanel.Summon: DrawSummon(content); break;
                case WorldPanel.Bestiary: DrawBestiary(content); break;
            }

            if (!string.IsNullOrEmpty(_armoryMessage))
                Label(new Rect(content.x, frame.yMax - 45f, content.width, 27f), _armoryMessage, _center, Gold);
        }

        private void DrawTowerArmory(Rect frame)
        {
            float leftWidth = 391f;
            var loadout = new Rect(frame.x, frame.y, leftWidth, 87f);
            Image(loadout, "CampaignParchment", Color.white, ScaleMode.StretchToFill);
            Label(new Rect(loadout.x, loadout.y + 3f, loadout.width, 21f), "전투 편성", _center, new Color(.30f, .14f, .065f));
            int slot = 0;
            for (int i = 0; i < TowerTypes.Length; i++)
            {
                if (!_armory.IsEquipped(i)) continue;
                Rect card = new(loadout.x + 10f + slot++ * 95f, loadout.y + 26f, 85f, 52f);
                PaintedCard(card, TowerColors[i], i == _armoryTower);
                Image(Inset(card, 4f), ArmoryTowerArt(i), Color.white);
                if (Hit(card, true)) _armoryTower = i;
            }
            while (slot < TowerTypes.Length)
            {
                Rect card = new(loadout.x + 10f + slot++ * 95f, loadout.y + 26f, 85f, 52f);
                Panel(card, Ink, Rim);
                Label(card, "+", _center, Gold);
            }

            for (int i = 0; i < TowerTypes.Length; i++)
            {
                var card = new Rect(frame.x + i * 99f, frame.y + 100f, 94f, 177f);
                PaintedCard(card, TowerColors[i], i == _armoryTower);
                Image(new Rect(card.x + 5f, card.y + 31f, 84f, 100f), ArmoryTowerArt(i), Color.white);
                Label(new Rect(card.x, card.y + 4f, card.width, 27f), TowerNames[i], _center, Cream);
                Label(new Rect(card.x, card.yMax - 43f, card.width, 23f), $"Lv.{_armory.Rank(i)}", _center, Gold);
                Label(new Rect(card.x, card.yMax - 22f, card.width, 17f),
                    _armory.IsEquipped(i) ? "편성됨" : "대기", _center, Cream);
                if (Hit(card, true))
                {
                    _armoryTower = i;
                    _armoryMessage = null;
                }
            }

            int selected = _armoryTower;
            var preview = new Rect(frame.x + 405f, frame.y, 261f, 295f);
            WorldFrame(preview);
            TitlePlaque(new Rect(preview.x + 14f, preview.y + 6f, 233f, 37f), TowerNames[selected]);
            Image(new Rect(preview.x + 38f, preview.y + 35f, 185f, 149f), "Glow", new Color(1f, .72f, .37f, .56f), ScaleMode.StretchToFill);
            Image(new Rect(preview.x + 51f, preview.y + 126f, 158f, 65f), "DisplayPedestal", Color.white);
            Image(new Rect(preview.x + 48f, preview.y + 40f, 165f, 127f), ArmoryTowerArt(selected), Color.white);
            var stats = new Rect(preview.x + 13f, preview.y + 180f, 235f, 24f);
            Panel(stats, Ink, Rim);
            Label(stats, $"Lv.{_armory.Rank(selected)}  ·  피해 {TowerDamage(selected)}  ·  사거리 {EffectiveRange(selected):0.00}", _center, Cream);
            Label(new Rect(preview.x + 13f, preview.y + 204f, 235f, 22f), TowerTraits[selected], _center, Cream);
            bool max = _armory.Rank(selected) == ArmoryProfile.MaxTowerRank;
            string upgrade = max ? "최대 레벨" : _armory.Manuals > 0 ? "교본 1장으로 강화" : $"강화 · {_armory.UpgradeCost(selected)}골드";
            if (WorldButton(new Rect(preview.x + 12f, preview.y + 238f, 119f, 39f), upgrade, true, !max))
                _armoryMessage = _armory.Upgrade(selected) ? "타워를 강화했습니다." : "골드가 부족합니다.";
            if (WorldButton(new Rect(preview.x + 136f, preview.y + 238f, 112f, 39f),
                _armory.IsEquipped(selected) ? "편성 해제" : "편성 추가", enabled: _armory.CanToggleTower(selected)))
                _armory.ToggleTower(selected);
        }

    }
}
