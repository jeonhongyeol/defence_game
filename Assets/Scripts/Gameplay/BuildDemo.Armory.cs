using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly string[] EliteTowers = { "ArcherElite", "CannonElite", "IceElite", "WizardElite" };
        private static readonly string[] TowerTraits = { "관통 화살", "범위 포격", "빙결 둔화", "은신 탐지" };
        private static readonly string[] HeroTraits = { "화염 공격과 타워 격려", "장거리 저격과 화살비", "충격파와 전투 골드 지원", "범위 둔화와 정지장" };
        private int _armoryTower;
        private int _catalogEnemy;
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
            Image(heading, "ArmoryPlaque", Color.white, ScaleMode.StretchToFill);
            string title = _worldPanel switch
            {
                WorldPanel.Towers => "타워 편성",
                WorldPanel.Shop => "보급 상점",
                WorldPanel.Summon => "별빛 소환",
                _ => "침식체 도감"
            };
            Label(heading, title, _heading, Gold);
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
            Panel(loadout, new Color(.65f, .44f, .24f), Gold);
            Label(new Rect(loadout.x, loadout.y + 3f, loadout.width, 21f), "전투 편성", _center, Cream);
            int slot = 0;
            for (int i = 0; i < TowerTypes.Length; i++)
            {
                if (!_armory.IsEquipped(i)) continue;
                Rect card = new(loadout.x + 10f + slot++ * 95f, loadout.y + 26f, 85f, 52f);
                Panel(card, TowerColors[i], Gold);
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
                Panel(card, Color.Lerp(TowerColors[i], Ink, .24f), i == _armoryTower ? Gold : Rim);
                Image(new Rect(card.x + 5f, card.y + 31f, 84f, 100f), ArmoryTowerArt(i), Color.white);
                Label(new Rect(card.x, card.y + 4f, card.width, 27f), TowerNames[i], _center, Cream);
                Label(new Rect(card.x, card.yMax - 43f, card.width, 23f), $"Lv.{_armory.Rank(i)}", _center, Gold);
                Label(new Rect(card.x, card.yMax - 22f, card.width, 17f),
                    _armory.IsEquipped(i) ? "편성 중" : "대기", _center, Cream);
                if (Hit(card, true))
                {
                    _armoryTower = i;
                    _armoryMessage = null;
                }
            }

            int selected = _armoryTower;
            var preview = new Rect(frame.x + 405f, frame.y, 261f, 295f);
            WorldFrame(preview);
            Label(new Rect(preview.x + 13f, preview.y + 11f, 235f, 29f), TowerNames[selected], _center, Gold);
            Image(new Rect(preview.x + 51f, preview.y + 126f, 158f, 65f), "DisplayPedestal", Color.white);
            Image(new Rect(preview.x + 48f, preview.y + 40f, 165f, 127f), ArmoryTowerArt(selected), Color.white);
            Label(new Rect(preview.x + 13f, preview.y + 180f, 235f, 24f),
                $"피해 {TowerDamage(selected)}  ·  사거리 {EffectiveRange(selected):0.00}", _center, Cream);
            Label(new Rect(preview.x + 13f, preview.y + 204f, 235f, 22f), TowerTraits[selected], _center, Cream);
            bool max = _armory.Rank(selected) == ArmoryProfile.MaxTowerRank;
            string upgrade = max ? "최대 레벨" : _armory.Manuals > 0 ? "교본 1 강화" : $"강화 {_armory.UpgradeCost(selected)}";
            if (WorldButton(new Rect(preview.x + 12f, preview.y + 238f, 119f, 39f), upgrade, true, !max))
                _armoryMessage = _armory.Upgrade(selected) ? "타워를 강화했습니다." : "골드가 부족합니다.";
            if (WorldButton(new Rect(preview.x + 136f, preview.y + 238f, 112f, 39f),
                _armory.IsEquipped(selected) ? "편성 해제" : "편성 추가", enabled: _armory.CanToggleTower(selected)))
                _armory.ToggleTower(selected);
        }

        private readonly struct Supply
        {
            public readonly string Title, Artwork, Reward, Cost;
            public readonly int GoldCost, GemCost, GoldReward, GemReward, Manuals;
            public readonly bool Starter;

            public Supply(string title, string artwork, string reward, string cost,
                int goldCost, int gemCost, int goldReward, int gemReward, int manuals, bool starter = false)
            {
                Title = title; Artwork = artwork; Reward = reward; Cost = cost;
                GoldCost = goldCost; GemCost = gemCost; GoldReward = goldReward;
                GemReward = gemReward; Manuals = manuals; Starter = starter;
            }
        }

        private static readonly Supply[] Supplies =
        {
            new("첫 보급", "LeonaElite", "강화 교본 2장", "골드 300", 300, 0, 0, 0, 2, true),
            new("수호자 교본", "TrainingScroll", "강화 교본 1장", "골드 210", 210, 0, 0, 0, 1),
            new("왕실 보급함", "RoyalChest", "골드 180 · 교본 1장", "보석 30", 0, 30, 180, 0, 1),
            new("별빛 주머니", "CoinPouch", "보석 12개", "골드 600", 600, 0, 0, 12, 0)
        };

        private void DrawShop(Rect frame)
        {
            for (int i = 0; i < Supplies.Length; i++)
            {
                Supply item = Supplies[i];
                var card = new Rect(frame.x + i * 167f, frame.y + 11f, 159f, 266f);
                Panel(card, Color.Lerp(TowerColors[i], Ink, .44f), Gold);
                Label(new Rect(card.x, card.y + 7f, card.width, 29f), item.Title, _center, Gold);
                Image(new Rect(card.x + 10f, card.y + 41f, card.width - 20f, 140f), item.Artwork, Color.white);
                Label(new Rect(card.x, card.y + 186f, card.width, 24f), item.Reward, _center, Cream);
                bool sold = item.Starter && _armory.StarterClaimed;
                if (WorldButton(new Rect(card.x + 9f, card.yMax - 49f, card.width - 18f, 43f),
                    sold ? "교환 완료" : item.Cost, true, !sold))
                    _armoryMessage = _armory.Exchange(item.GoldCost, item.GemCost, item.GoldReward,
                        item.GemReward, item.Manuals, item.Starter) ? "보급품을 받았습니다." : "재화가 부족합니다.";
            }
        }

        private void DrawSummon(Rect frame)
        {
            var portal = new Rect(frame.x + 18f, frame.y + 1f, 301f, 218f);
            Image(portal, "SummonPortal", Color.white);
            float halo = .38f + Mathf.Sin(Time.unscaledTime * 2.4f) * .12f;
            Image(new Rect(portal.center.x - 61f, portal.y + 50f, 122f, 115f), "Glow",
                new Color(.69f, .46f, 1f, halo));
            string next = _armory.SummonCount < 3 ? HeroNames[_armory.SummonCount + 1] : "강화 교본";
            Label(new Rect(frame.x + 13f, frame.y + 216f, 310f, 23f), $"다음 소환 · {next}", _center, Gold);
            if (WorldButton(new Rect(frame.x + 7f, frame.y + 246f, 153f, 44f), "1회 · 보석 20"))
                RunSummon(1);
            if (WorldButton(new Rect(frame.x + 166f, frame.y + 246f, 157f, 44f), "10회 · 보석 180", true))
                RunSummon(10);

            for (int i = 0; i < HeroNames.Length; i++)
            {
                var card = new Rect(frame.x + 340f + (i % 2) * 159f, frame.y + (i / 2) * 142f, 151f, 134f);
                bool unlocked = _armory.IsHeroUnlocked(i);
                bool selected = (int)_armory.SelectedHero == i;
                Panel(card, Ink, selected ? Gold : Rim);
                Image(new Rect(card.x + 10f, card.y + 5f, 131f, 81f), HeroArt[i],
                    unlocked ? Color.white : new Color(.42f, .44f, .49f));
                Label(new Rect(card.x, card.y + 87f, card.width, 23f),
                    $"{HeroNames[i]} · {(selected ? "출전" : unlocked ? "선택" : "잠김")}", _center, Cream);
                Label(new Rect(card.x, card.y + 109f, card.width, 20f), HeroTraits[i], _center, Cream);
                if (Hit(card, unlocked))
                {
                    _armory.SetHero(i);
                    _armoryMessage = $"{HeroNames[i]} 출전 준비 완료";
                }
            }
        }

        private void RunSummon(int count)
        {
            int previous = _armory.SummonCount;
            if (!_armory.Summon(count))
            {
                _armoryMessage = "보석이 부족합니다.";
                return;
            }
            _armoryMessage = previous < 3 && count == 1 ? $"{HeroNames[previous + 1]} 영웅을 해금했습니다."
                : count == 10 ? "소환 보상을 받았습니다." : "강화 교본 1장을 받았습니다.";
        }

        private static readonly string[][] Enemies =
        {
            new[] { "붉은 침식체", "Bloom", "체력 1", "이동 2.5", "한 겹으로 이루어진 기본 침식체입니다." },
            new[] { "푸른 침식체", "Bloom", "겹 체력 1", "이동 3.2", "파괴하면 붉은 침식체로 바뀝니다." },
            new[] { "철갑 침식체", "Armored", "겹 체력 1", "이동 2.2", "화살과 빙결 피해에 면역입니다. 포격이나 마법으로 공격하세요." },
            new[] { "세라믹 침식체", "Ceramic", "겹 체력 10", "이동 4.5", "외피가 깨지면 분홍 침식체 둘로 갈라집니다." },
            new[] { "군집 비행체", "Cluster", "겹 체력 200", "이동 1.4", "파괴하면 세라믹 침식체 넷으로 갈라집니다." },
            new[] { "아이어노스", "Airship", "체력은 스테이지별", "이동 0.9", "일정 시간마다 체력을 회복합니다." },
            new[] { "볼텍스", "StormShip", "체력은 스테이지별", "이동 1.35", "돌풍으로 가속하며 가까운 타워의 연사를 늦춥니다." },
            new[] { "글라키에스", "GlacierShip", "체력은 스테이지별", "이동 0.9", "분열체를 부르고 가까운 타워를 얼립니다." },
            new[] { "화염룡 이그니스", "Ignis", "체력은 스테이지별", "이동 1.05", "불꽃을 내뿜어 가까운 타워의 연사를 늦춥니다." }
        };

        private void DrawBestiary(Rect frame)
        {
            for (int i = 0; i < Enemies.Length; i++)
            {
                var card = new Rect(frame.x + i % 3 * 125f, frame.y + i / 3 * 95f, 118f, 88f);
                Panel(card, new Color(.33f, .22f, .14f), i == _catalogEnemy ? Gold : Rim);
                Image(new Rect(card.x + 20f, card.y + 5f, 78f, 57f), Enemies[i][1], EnemyTint(i));
                Label(new Rect(card.x, card.y + 63f, card.width, 21f), Enemies[i][0], _center, Cream);
                if (Hit(card, true)) _catalogEnemy = i;
            }

            string[] enemy = Enemies[_catalogEnemy];
            var details = new Rect(frame.x + 387f, frame.y, 279f, 285f);
            WorldFrame(details);
            Label(new Rect(details.x + 13f, details.y + 11f, 253f, 29f), enemy[0], _center, Gold);
            Image(new Rect(details.x + 25f, details.y + 47f, 229f, 114f), enemy[1], EnemyTint(_catalogEnemy));
            Label(new Rect(details.x + 16f, details.y + 171f, 247f, 27f), $"{enemy[2]}  ·  {enemy[3]}", _center, Cream);
            Label(new Rect(details.x + 20f, details.y + 205f, 239f, 67f), enemy[4], _body, Cream);
        }

        private static Color EnemyTint(int index) => index == 0 ? new Color(1f, .36f, .36f)
            : index == 1 ? new Color(.38f, .69f, 1f) : Color.white;
    }
}
