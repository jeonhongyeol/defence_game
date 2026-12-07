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
                new("첫 보급", "LeonaElite", "강화 교본 2장", goldCost: 300, manuals: 2, starter: true),
                new("수호자 교본", "TrainingScroll", "강화 교본 1장", goldCost: 210, manuals: 1),
                new("왕실 보급함", "RoyalChest", "골드 180 · 교본 1장", gemCost: 30, gold: 180, manuals: 1),
                new("원정대 보급", "CrossedSwords", "교본 2장 · 보석 4개", goldCost: 520, gems: 4, manuals: 2)
            },
            new Supply[]
            {
                new("작은 별빛", "Gem", "보석 12개", goldCost: 600, gems: 12),
                new("작은 보석 주머니", "GemHeap", "보석 22개", goldCost: 980, gems: 22),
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
                new("왕실 보물", "DailyGrand", "보물 상자 2개", gemCost: 60, chests: 2)
            }
        };

        private int _shopTab;
        private int _rosterHero = -1;
        private enum SummonPage { Altar, Roster, Guide, Result }
        private SummonPage _summonPage;
        private float _summonStart;
        private int _summonCount, _summonFirst, _summonHeroes;

        private void DrawShop(Rect frame)
        {
            for (int i = 0; i < ShopTabs.Length; i++)
                if (WorldButton(new Rect(frame.x + i * 148f, frame.y, 141f, 36f), ShopTabs[i], _shopTab == i))
                {
                    _shopTab = i;
                    _armoryMessage = null;
                }
            if (WorldButton(new Rect(frame.xMax - 64f, frame.y + 1f, 63f, 34f), $"상자 {_armory.Chests}"))
            {
                _chestReveal = false;
                _armoryMessage = null;
                _worldPanel = WorldPanel.Treasure;
            }

            Supply[] items = Catalog[_shopTab];
            float width = Mathf.Min(198f, (frame.width - (items.Length - 1) * 8f) / items.Length);
            float start = frame.center.x - (width * items.Length + (items.Length - 1) * 8f) * .5f;
            for (int i = 0; i < items.Length; i++)
            {
                Supply item = items[i];
                var card = new Rect(start + i * (width + 8f), frame.y + 46f, width, 248f);
                PaintedCard(card, TowerColors[i]);
                Image(new Rect(card.x + 15f, card.y + 34f, width - 30f, 139f), "Glow",
                    new Color(1f, .73f, .28f, .58f));
                Image(new Rect(card.x + 11f, card.y + 37f, width - 22f, 130f), item.Image, Color.white);
                var title = new Rect(card.x + 5f, card.y + 8f, width - 10f, 32f);
                Image(title, "CampaignPlaque", Color.white, ScaleMode.StretchToFill);
                Label(Inset(title, 3f), item.Title, _center, Gold);
                Label(new Rect(card.x, card.y + 166f, width, 27f), item.Contents, _center, Cream);
                bool sold = item.Starter && _armory.StarterClaimed;
                string price = item.GoldCost > 0 ? $"골드 {item.GoldCost}" : $"보석 {item.GemCost}";
                if (WorldButton(new Rect(card.x + 13f, card.yMax - 49f, width - 26f, 38f), sold ? "교환 완료" : price, true, !sold))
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

        private void DrawSummonRoster(Rect frame)
        {
            if (_rosterHero < 0) _rosterHero = (int)_armory.SelectedHero;
            var collection = new Rect(frame.x, frame.y, 246f, 290f);
            var showcase = new Rect(frame.x + 254f, frame.y, 216f, 290f);
            var details = new Rect(frame.xMax - 187f, frame.y, 187f, 290f);
            WorldFrame(collection);
            WorldFrame(details);

            for (int i = 0; i < HeroNames.Length; i++)
            {
                var card = new Rect(collection.x + 12f + i % 2 * 113f, collection.y + 12f + i / 2 * 132f, 109f, 127f);
                bool unlocked = _armory.IsHeroUnlocked(i);
                PaintedCard(card, TowerColors[i], _rosterHero == i);
                Image(new Rect(card.x + 5f, card.y + 5f, 99f, 94f), HeroArt[i],
                    unlocked ? Color.white : new Color(.43f, .46f, .53f));
                var tag = new Rect(card.x + 5f, card.yMax - 27f, card.width - 10f, 21f);
                Fill(tag, Ink, 4f);
                Label(tag, unlocked ? HeroNames[i] : $"{HeroNames[i]} · 잠김", _center, Cream);
                if (Hit(card, true)) _rosterHero = i;
            }

            int selected = _rosterHero;
            bool owned = _armory.IsHeroUnlocked(selected);
            bool deployed = (int)_armory.SelectedHero == selected;
            Image(showcase, "Glow", new Color(.48f, .87f, 1f, .75f), ScaleMode.StretchToFill);
            Image(new Rect(showcase.x + 8f, showcase.y + 164f, 200f, 80f), "DisplayPedestal", Color.white);
            Image(new Rect(showcase.x + 12f, showcase.y + 8f, 192f, 213f),
                selected == 0 ? Skins[_armory.Skin] : HeroArt[selected], owned ? Color.white : Rim);
            TitlePlaque(new Rect(showcase.x + 2f, showcase.y + 228f, showcase.width - 4f, 52f), HeroNames[selected]);

            Label(new Rect(details.x + 9f, details.y + 10f, 169f, 24f), owned ? "전투 능력" : "소환으로 획득", _center, Gold);
            HeroDetail(details, 39f, "CrossedSwords", $"기본 피해 {HeroBaseDamage()}");
            HeroDetail(details, 74f, "TargetCoin", $"공격 사거리 {HeroAttackRange((HeroId)selected):0.0}");
            if (_returnToPrep)
                HeroDetail(details, 109f, "ForgeSword", $"무기 강화 +{_armory.Weapon}");
            else if (WorldButton(new Rect(details.x + 10f, details.y + 108f, 167f, 34f),
                $"대장간 · 무기 +{_armory.Weapon}"))
            {
                _armoryMessage = null;
                _worldPanel = WorldPanel.Forge;
            }
            Label(new Rect(details.x + 11f, details.y + 149f, 165f, 31f), HeroTraits[selected], _body, Cream);
            if (WorldButton(new Rect(details.x + 10f, details.y + 188f, 167f, 41f),
                deployed ? "출전 중" : owned ? "출전하기" : "별빛 소환", true, !deployed))
            {
                if (owned) _armory.SetHero(selected);
                else _summonPage = SummonPage.Altar;
            }
            if (WorldButton(new Rect(details.x + 10f, details.y + 235f, 167f, 41f),
                _returnToPrep ? "전투 준비로" : "소환 제단"))
            {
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
            var row = new Rect(panel.x + 10f, panel.y + y, panel.width - 20f, 30f);
            Panel(row, Ink, Rim);
            Image(new Rect(row.x + 6f, row.y + 3f, 24f, 24f), art, Color.white);
            Label(new Rect(row.x + 36f, row.y + 3f, row.width - 42f, 24f), text, _body, Cream);
        }
    }
}
