using System;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly string[] ShopTabs = { "패키지", "보석", "골드", "상자" };
        private static readonly string[] OrbitCards = { "LeonaElite", "ArcherElite", "Silvia", "IceElite", "Volt", "WizardElite", "Arcana", "CannonElite" };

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
                WorldFrame(card);
                Fill(Inset(card, 12f), Color.Lerp(TowerColors[i], Ink, .38f), 7f);
                Image(new Rect(card.x + 15f, card.y + 34f, width - 30f, 139f), "Glow",
                    new Color(1f, .73f, .28f, .58f));
                Image(new Rect(card.x + 11f, card.y + 37f, width - 22f, 130f), item.Image, Color.white);
                Label(new Rect(card.x, card.y + 13f, width, 26f), item.Title, _center, Gold);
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
            Vector2 center = new(frame.center.x, frame.y + 117f);
            DrawOrbit(center, time * .55f, false);
            Image(new Rect(center.x - 88f, center.y - 92f + Mathf.Sin(time * 2f) * 4f, 176f, 175f), "Core", Color.white);
            Image(new Rect(center.x - 105f, center.y - 93f, 210f, 210f), "Ring", new Color(.46f, .93f, 1f, .52f));
            DrawOrbit(center, time * .55f, true);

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

        private void DrawOrbit(Vector2 center, float phase, bool foreground)
        {
            for (int i = 0; i < OrbitCards.Length; i++)
            {
                float angle = phase + i * (2f * Mathf.PI / OrbitCards.Length);
                float depth = Mathf.Sin(angle);
                if ((depth >= 0f) != foreground) continue;
                float size = Mathf.Lerp(.71f, 1.19f, (.5f + depth * .5f));
                float x = center.x + Mathf.Cos(angle) * 232f;
                float y = center.y + depth * 56f;
                Rect card = new(x - 29f * size, y - 41f * size, 58f * size, 82f * size);
                Image(card, "SummonFrame", Color.white, ScaleMode.StretchToFill);
                Image(Inset(card, 7f), OrbitCards[i], foreground ? Color.white : new Color(.84f, .87f, .90f));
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
            for (int i = 0; i < HeroNames.Length; i++)
            {
                var card = new Rect(frame.x + i * 166f, frame.y + 18f, 158f, 216f);
                bool unlocked = _armory.IsHeroUnlocked(i);
                bool active = (int)_armory.SelectedHero == i;
                Panel(card, Ink, active ? Gold : Rim);
                Image(new Rect(card.x + 8f, card.y + 3f, 142f, 140f), HeroArt[i],
                    unlocked ? Color.white : new Color(.46f, .48f, .54f));
                Label(new Rect(card.x, card.y + 144f, card.width, 23f), HeroNames[i], _center, Cream);
                Label(new Rect(card.x, card.y + 171f, card.width, 22f), HeroTraits[i], _center, Rim);
                Label(new Rect(card.x, card.y + 193f, card.width, 20f),
                    active ? "출전 중" : unlocked ? "출전하기" : "잠김", _center, Gold);
                if (Hit(card, unlocked)) _armory.SetHero(i);
            }
            if (WorldButton(new Rect(frame.center.x - 105f, frame.y + 251f, 210f, 43f),
                _returnToPrep ? "전투 준비로" : "제단으로"))
            {
                if (_returnToPrep)
                {
                    _returnToPrep = false;
                    _worldPanel = WorldPanel.Prep;
                }
                _summonPage = SummonPage.Altar;
            }
        }
    }
}
