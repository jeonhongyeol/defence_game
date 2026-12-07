using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly string[] ShopTabs = { "패키지", "보석", "골드", "상자" };

        private readonly struct Supply
        {
            public readonly string Title, Image, Contents;
            public readonly int GoldCost, GemCost, Gold, Gems, Manuals, Chests;
            public readonly bool Starter;

            public Supply(string title, string image, string contents, int goldCost = 0, int gemCost = 0,
                int gold = 0, int gems = 0, int manuals = 0, int chests = 0, bool starter = false)
            {
                Title = title;
                Image = image;
                Contents = contents;
                GoldCost = goldCost;
                GemCost = gemCost;
                Gold = gold;
                Gems = gems;
                Manuals = manuals;
                Chests = chests;
                Starter = starter;
            }
        }

        private static readonly Supply[][] Catalog =
        {
            new Supply[]
            {
                new("첫 보급", "ShopStarter", "강화 교본 2장", goldCost: 300, manuals: 2, starter: true),
                new("수호자 교본", "ShopCards", "강화 교본 1장", goldCost: 210, manuals: 1),
                new("왕실 보급함", "ShopRoyal", "골드 180 · 교본 1장", gemCost: 30, gold: 180, manuals: 1),
                new("원정대 보급", "ShopGems", "교본 2장 · 보석 4개", goldCost: 520, gems: 4, manuals: 2)
            },
            new Supply[]
            {
                new("작은 별빛", "Gem", "보석 12개", goldCost: 600, gems: 12),
                new("작은 보석 주머니", "ShopGems", "보석 22개", goldCost: 980, gems: 22),
                new("별빛 보관함", "RoyalChest", "보석 42개", goldCost: 1800, gems: 42)
            },
            new Supply[]
            {
                new("동전 주머니", "CoinPouch", "골드 200", gemCost: 8, gold: 200),
                new("교역 보급금", "GoldHeap", "골드 490", gemCost: 18, gold: 490),
                new("왕실 금고", "DailyGrand", "골드 875", gemCost: 30, gold: 875)
            },
            new Supply[]
            {
                new("탐험 보물", "QuestChest", "보물 상자 1개", goldCost: 1600, chests: 1),
                new("별빛 보물", "RoyalChest", "보물 상자 1개", gemCost: 30, chests: 1),
                new("왕실 보물", "ShopRoyal", "보물 상자 2개", gemCost: 60, chests: 2)
            }
        };

        private int _shopTab;
        private int _rosterHero = -1;
        private enum SummonPage { Altar, Roster, Guide, Result }
        private SummonPage _summonPage;
        private float _summonStart;
        private int _summonCount, _summonFirst, _summonHeroes;

        private static readonly Color[] ShopColors =
        {
            new(.69f, .31f, .13f), new(.20f, .54f, .34f), new(.53f, .28f, .72f), new(.16f, .46f, .73f)
        };

        private void DrawShop(Rect frame)
        {
            WorldFrame(Inset(frame, -3f));
            for (int i = 0; i < ShopTabs.Length; i++)
                if (WorldButton(new Rect(frame.x + 13f + i * 150f, frame.y - 4f, 141f, 33f), ShopTabs[i], _shopTab == i))
                {
                    _shopTab = i;
                    _armoryMessage = null;
                }
            if (WorldButton(new Rect(frame.xMax - 75f, frame.y - 4f, 67f, 33f), $"상자 {_armory.Chests}"))
            {
                _chestReveal = false;
                _armoryMessage = null;
                _worldPanel = WorldPanel.Treasure;
                return;
            }

            Supply[] items = Catalog[_shopTab];
            const float gap = 11f;
            float width = Mathf.Min(192f, (frame.width - 23f - (items.Length - 1) * gap) / items.Length);
            float start = frame.center.x - (width * items.Length + (items.Length - 1) * gap) * .5f;
            for (int i = 0; i < items.Length; i++)
            {
                Supply item = items[i];
                var card = new Rect(start + i * (width + gap), frame.y + 41f, width, frame.height - 49f);
                Color color = ShopColors[i];
                bool sold = item.Starter && _armory.StarterClaimed;
                IllustratedTile(card, color, item.Image, available: !sold, top: 32f, bottom: 71f);
                var title = new Rect(card.x - 1f, card.y + 1f, card.width + 2f, 29f);
                Panel(title, Color.Lerp(color, Ink, .22f), Gold);
                Label(Inset(title, 3f), item.Title, _center, Cream);
                var contents = new Rect(card.x + 7f, card.yMax - 69f, width - 14f, 22f);
                Fill(contents, Ink, 5f);
                Label(Inset(contents, 2f), item.Contents, _center, Cream);
                string price = item.GoldCost > 0 ? $"{item.GoldCost:N0} 골드" : $"{item.GemCost:N0} 보석";
                if (WorldButton(new Rect(card.x + 10f, card.yMax - 43f, width - 20f, 40f), sold ? "교환 완료" : price, true, !sold))
                {
                    bool bought = _armory.Exchange(item.GoldCost, item.GemCost, item.Gold, item.Gems, item.Manuals, item.Starter, item.Chests);
                    _armoryMessage = bought ? $"{item.Contents} 획득" : "재화가 부족합니다.";
                    if (bought) _sound.Effect();
                }
            }
        }

        private void DrawSummon(Rect frame)
        {
            switch (_summonPage)
            {
                case SummonPage.Roster: DrawSummonRoster(frame); return;
                case SummonPage.Guide: DrawSummonGuide(frame); return;
                case SummonPage.Result: DrawSummonResult(frame); return;
            }

            float time = Time.unscaledTime;
            var scene = new Rect(frame.x, frame.y, frame.width, 203f);
            Panel(scene, Ink, Gold);
            if (Event.current.type == EventType.Repaint)
            {
                Rect artwork = Inset(scene, 3f);
                Texture2D landscape = _art.Texture("AltarLandscape");
                float visibleHeight = Mathf.Min(.98f, artwork.height * landscape.width / (artwork.width * landscape.height));
                GUI.DrawTextureWithTexCoords(artwork, landscape, new Rect(0f, .98f - visibleHeight, 1f, visibleHeight));
            }
            Vector2 center = new(frame.center.x, scene.center.y);
            if (!_armory.LowEffects)
                Image(new Rect(center.x - 120f, center.y - 85f, 240f, 168f), "Glow",
                    new Color(.69f, .45f, 1f, .33f + Mathf.Sin(time * 2f) * .10f), ScaleMode.StretchToFill);

            string next = _armory.SummonCount < 3 ? HeroNames[_armory.SummonCount + 1] : "강화 교본";
            Label(new Rect(frame.x, frame.y + 208f, frame.width, 23f), $"다음 소환 · {next}", _center, Gold);
            if (WorldButton(new Rect(frame.x + 102f, frame.y + 242f, 218f, 49f), "1회 소환 · 보석 20"))
                RunSummon(1);
            if (WorldButton(new Rect(frame.x + 335f, frame.y + 242f, 218f, 49f), "10회 소환 · 보석 180", true))
                RunSummon(10);
            if (WorldButton(new Rect(frame.x + 3f, frame.y + 252f, 91f, 36f), "소환 안내"))
                _summonPage = SummonPage.Guide;
            if (WorldButton(new Rect(frame.xMax - 104f, frame.y + 252f, 101f, 36f), "보유 영웅"))
                _summonPage = SummonPage.Roster;
        }

        private void RunSummon(int count)
        {
            int previous = _armory.SummonCount;
            if (!_armory.Summon(count))
            {
                _armoryMessage = "보석이 부족합니다.";
                return;
            }
            _summonFirst = previous + 1;
            _summonCount = count;
            _summonHeroes = Mathf.Min(count, Mathf.Max(0, 3 - previous));
            _summonStart = Time.unscaledTime;
            _summonPage = SummonPage.Result;
            _armoryMessage = null;
            _sound.Effect();
        }

        private void DrawSummonResult(Rect frame)
        {
            float elapsed = Time.unscaledTime - _summonStart;
            Image(new Rect(frame.center.x - 194f, frame.y - 9f, 388f, 253f), "Glow", new Color(.93f, .55f, 1f, .85f));
            if (elapsed < .60f)
            {
                Image(new Rect(frame.center.x - 87f, frame.y + 23f, 174f + elapsed * 24f, 178f), "Core", Color.white);
                return;
            }

            int manuals = _summonCount - _summonHeroes;
            int cards = _summonHeroes + (manuals > 0 ? 1 : 0);
            float start = frame.center.x - cards * 124f * .5f;
            for (int i = 0; i < cards; i++)
            {
                float rise = Mathf.SmoothStep(0f, 1f, (elapsed - .60f - i * .09f) * 4f);
                if (rise <= 0f) continue;
                bool hero = i < _summonHeroes;
                int index = _summonFirst + i;
                Rect card = new(start + i * 124f, frame.y + 51f + (1f - rise) * 40f, 112f, 139f);
                Image(card, "SummonFrame", Color.white, ScaleMode.StretchToFill);
                Image(new Rect(card.x + 9f, card.y + 5f, 94f, 95f), hero ? HeroArt[index] : "TrainingScroll", Color.white);
                Label(new Rect(card.x, card.yMax - 34f, card.width, 24f),
                    hero ? HeroNames[index] : $"교본 {manuals}장", _center, Gold);
            }

            Label(new Rect(frame.x, frame.y + 205f, frame.width, 25f), "소환 보상을 받았습니다", _center, Cream);
            if (WorldButton(new Rect(frame.center.x - 180f, frame.y + 242f, 171f, 43f), "제단으로"))
                _summonPage = SummonPage.Altar;
            if (WorldButton(new Rect(frame.center.x + 9f, frame.y + 242f, 171f, 43f), "보유 영웅", true))
                _summonPage = SummonPage.Roster;
        }

        private void DrawSummonGuide(Rect frame)
        {
            Label(new Rect(frame.x + 19f, frame.y + 27f, 624f, 47f), "소환 순서", _title, Gold);
            for (int i = 1; i < HeroNames.Length; i++)
                RewardCard(new Rect(frame.x + 50f + 162f * (i - 1), frame.y + 84f, 144f, 114f), HeroArt[i], HeroNames[i]);
            Label(new Rect(frame.x + 38f, frame.y + 204f, 590f, 44f),
                "세 영웅을 표시된 순서대로 얻습니다. 모두 얻은 뒤에는 소환할 때마다 강화 교본 1장을 받습니다.", _body, Cream);
            if (WorldButton(new Rect(frame.center.x - 102f, frame.y + 252f, 204f, 39f), "제단으로"))
                _summonPage = SummonPage.Altar;
        }

        private static readonly string[] HeroSkillIcons = { "FlameSkill", "ArrowShot", "ShellShot", "ArcaneShot" };

        private void DrawSummonRoster(Rect frame)
        {
            if (_rosterHero < 0) _rosterHero = (int)_armory.SelectedHero;
            var collection = new Rect(frame.x, frame.y, 218f, frame.height);
            var showcase = new Rect(collection.xMax + 8f, frame.y, 238f, frame.height);
            var details = new Rect(showcase.xMax + 8f, frame.y, frame.xMax - showcase.xMax - 8f, frame.height);
            WorldFrame(collection);
            WorldFrame(details);

            for (int i = 0; i < HeroNames.Length; i++)
            {
                var card = new Rect(collection.x + 10f + i % 2 * 101f, collection.y + 11f + i / 2 * 123f, 96f, 119f);
                bool unlocked = _armory.IsHeroUnlocked(i);
                IllustratedTile(card, TowerColors[i], HeroArt[i], _rosterHero == i, unlocked, top: 25f, bottom: 23f, portrait: true);
                var tag = new Rect(card.x + 4f, card.y + 3f, card.width - 8f, 21f);
                Fill(tag, Ink, 4f);
                Label(tag, HeroNames[i], _center, Cream);
                Label(new Rect(card.x + 3f, card.yMax - 22f, card.width - 6f, 18f),
                    unlocked ? $"Lv.{_armory.HeroRank(i)}" : "잠김", _center, unlocked ? Gold : Rim);
                if (Hit(card, true))
                {
                    _rosterHero = i;
                    _armoryMessage = null;
                }
            }

            int selected = _rosterHero;
            bool owned = _armory.IsHeroUnlocked(selected);
            bool deployed = (int)_armory.SelectedHero == selected;
            int level = _armory.HeroRank(selected);
            Image(new Rect(showcase.x, showcase.y - 11f, showcase.width, 243f), "Glow",
                new Color(.40f, .84f, 1f, .78f), ScaleMode.StretchToFill);
            Image(new Rect(showcase.x + 14f, showcase.y + 154f, 210f, 74f), "ShowcasePedestal", Color.white);
            float bounce = _armory.LowEffects ? 0f : Mathf.Sin(Time.unscaledTime * 2.2f) * 2f;
            Image(new Rect(showcase.x + 18f, showcase.y + bounce, 202f, 200f),
                selected == 0 ? Skins[_armory.Skin] : HeroArt[selected], owned ? Color.white : Rim);
            TitlePlaque(new Rect(showcase.x + 2f, showcase.y + 209f, showcase.width - 4f, 48f), HeroNames[selected]);

            TitlePlaque(new Rect(details.x + 13f, details.y - 11f, details.width - 26f, 35f),
                owned ? $"Lv.{level}" : "잠김");
            HeroDetail(details, 29f, "CrossedSwords", $"시작 피해 {HeroBaseDamage(selected) + level / 3}");
            HeroDetail(details, 60f, "TargetCoin", $"사거리 {HeroAttackRange((HeroId)selected):0.0}");
            var skills = new Rect(details.x + 12f, details.y + 96f, details.width - 24f, 68f);
            Panel(skills, Ink, Rim);
            DrawHeroSkill(new Rect(skills.x + 10f, skills.y + 5f, 42f, 38f), HeroSkillIcons[selected]);
            DrawHeroSkill(new Rect(skills.x + 64f, skills.y + 5f, 42f, 38f), "RallySkill");
            var weapon = new Rect(skills.x + 118f, skills.y + 5f, 73f, 38f);
            if (_returnToPrep)
                DrawHeroSkill(weapon, "ForgeSword");
            else if (WorldButton(weapon, "대장간"))
            {
                _worldPanel = WorldPanel.Forge;
                _armoryMessage = null;
            }
            Label(new Rect(skills.x + 4f, skills.y + 44f, skills.width - 8f, 19f), HeroTraits[selected], _center, Cream);
            bool max = level == ArmoryProfile.MaxHeroRank;
            string upgrade = !owned ? "소환으로 획득" : max ? "최대 레벨" : $"LEVEL UP · {_armory.HeroUpgradeCost(selected):N0}골드";
            if (WorldButton(new Rect(details.x + 9f, details.y + 172f, details.width - 18f, 43f), upgrade, true, !max || !owned, art: "ActionGreen"))
            {
                if (!owned)
                {
                    _summonPage = SummonPage.Altar;
                    _armoryMessage = null;
                }
                else
                {
                    bool upgraded = _armory.UpgradeHero(selected);
                    _armoryMessage = upgraded ? $"{HeroNames[selected]} Lv.{_armory.HeroRank(selected)}" : "골드가 부족합니다.";
                    if (upgraded) _sound.Effect();
                }
            }
            if (WorldButton(new Rect(details.x + 9f, details.y + 221f, 109f, 32f), deployed ? "출전 중" : "출전하기",
                enabled: owned && !deployed))
            {
                _armory.SetHero(selected);
                _armoryMessage = null;
            }
            if (WorldButton(new Rect(details.x + 124f, details.y + 221f, details.width - 133f, 32f),
                _returnToPrep ? "준비로" : "소환"))
            {
                _armoryMessage = null;
                if (_returnToPrep)
                {
                    _returnToPrep = false;
                    _worldPanel = WorldPanel.Prep;
                }
                _summonPage = SummonPage.Altar;
            }
        }

        private void HeroDetail(Rect panel, float y, string art, string text)
        {
            var row = new Rect(panel.x + 12f, panel.y + y, panel.width - 24f, 27f);
            Panel(row, Ink, Rim);
            Image(new Rect(row.x + 5f, row.y + 2f, 23f, 23f), art, Color.white);
            Label(new Rect(row.x + 33f, row.y + 2f, row.width - 38f, 23f), text, _body, Cream);
        }

        private void DrawHeroSkill(Rect rect, string art)
        {
            PaintedCard(rect, new Color(.30f, .44f, .52f));
            Image(Inset(rect, 4f), art, Color.white);
        }
    }
}
