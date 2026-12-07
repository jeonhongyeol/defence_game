using System;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private void DrawPatrol(Rect body)
        {
            int minutes = _armory.PatrolMinutes;
            Rect landscape = new(body.x + 61f, body.y + 4f, 524f, 126f);
            Panel(landscape, Ink, Gold);
            Image(Inset(landscape, 3f), "WorldIslands", Color.white, ScaleMode.ScaleAndCrop);
            float t = Mathf.PingPong(Time.unscaledTime * .23f, 1f);
            Image(new Rect(landscape.x + 30f + 394f * t, landscape.y + 25f + Mathf.Sin(t * 26f) * 4f, 87f, 93f),
                "PatrolKnight", Color.white);
            Image(new Rect(body.x + 169f, body.y + 136f, 32f, 32f), "PatrolClock", Color.white);
            Label(new Rect(body.x + 205f, body.y + 136f, 248f, 32f),
                $"{TimeSpan.FromMinutes(minutes):hh\\:mm} / 12:00", _center, Gold);
            RewardCard(new Rect(body.x+61f, body.y+176f, 120f, 85f), "Coin", ArmoryProfile.PatrolGold(minutes).ToString());
            RewardCard(new Rect(body.x+195f, body.y+176f, 120f, 85f), "RuneLight", ArmoryProfile.PatrolShards(minutes).ToString());
            RewardCard(new Rect(body.x+329f, body.y+176f, 120f, 85f), "Gem", ArmoryProfile.PatrolGems(minutes).ToString());
            RewardCard(new Rect(body.x+463f, body.y+176f, 120f, 85f), "RoyalChest", ArmoryProfile.PatrolChests(minutes).ToString());
            if (WorldButton(new Rect(body.x + 73f, body.y + 268f, 240f, 43f), "빠른 순찰 · 보석 3개", enabled: _armory.CanQuickPatrol))
                if (_armory.ClaimPatrol(true)) _armoryMessage = "1시간 순찰 보상을 받았습니다.";
            if (WorldButton(new Rect(body.x + 329f, body.y + 268f, 240f, 43f), "순찰 보상 받기", true, minutes > 0))
                if (_armory.ClaimPatrol(false)) _armoryMessage = "누적 순찰 보상을 받았습니다.";
        }

        private void DrawRunes(Rect body)
        {
            var sockets = new Rect(body.x + 5f, body.y, 313f, 306f);
            Panel(sockets, new Color(.14f, .15f, .24f), Gold);
            Image(new Rect(sockets.x + 37f, sockets.y + 28f, 238f, 238f), "Ring", new Color(.44f, .73f, 1f));
            Image(new Rect(sockets.x + 118f, sockets.y + 111f, 76f, 76f), "Core", Color.white);
            for (int i = 0; i < Runes.Length; i++)
            {
                float angle = (i / 6f) * Mathf.PI * 2f - Mathf.PI * .5f;
                Vector2 center = new(sockets.center.x + Mathf.Cos(angle) * 91f, sockets.center.y + Mathf.Sin(angle) * 91f);
                Rect token = new(center.x - 33f, center.y - 33f, 66f, 66f);
                Image(token, Runes[i], _armory.RuneBonus(i) > 0 ? Color.white : new Color(.53f, .56f, .66f));
                if (Hit(token, true)) _rune = i;
            }

            var inventory = new Rect(body.x + 331f, body.y, 310f, 306f);
            WorldFrame(inventory);
            Label(new Rect(inventory.x + 10f, inventory.y + 10f, 290f, 28f), $"보유 룬 · 룬 조각 {_armory.Shards}개", _center, Gold);
            for (int i = 0; i < Runes.Length; i++)
            {
                var card = new Rect(inventory.x + 16f + i % 3 * 94f, inventory.y + 49f + i / 3 * 63f, 87f, 58f);
                Panel(card, Ink, _rune == i ? Gold : Rim);
                Image(new Rect(card.x + 3f, card.y + 4f, 43f, 49f), Runes[i], Color.white);
                Label(new Rect(card.x + 45f, card.y, 40f, card.height), $"Lv.{_armory.RuneRank(i)}", _center, Cream);
                if (Hit(card, true)) _rune = i;
            }
            Label(new Rect(inventory.x + 16f, inventory.y + 182f, 278f, 25f), $"{RuneNames[_rune]} · {RuneEffects[_rune]}", _center, Cream);
            Label(new Rect(inventory.x + 12f, inventory.y + 209f, 286f, 24f),
                _armory.RuneSetBonus > 0 ? "세트 효과 적용 중 · 영웅 피해 +1" : "6가지 속성 장착 시 영웅 피해 +1", _center, Gold);
            if (WorldButton(new Rect(inventory.x + 14f, inventory.y + 244f, 143f, 42f), "룬 조각 4개로 합성", true,
                _armory.RuneRank(_rune) < 3 && _armory.Shards >= ArmoryProfile.RuneCost))
                _armory.FuseRune(_rune);
            if (WorldButton(new Rect(inventory.x + 161f, inventory.y + 244f, 135f, 42f),
                _armory.RuneBonus(_rune) > 0 ? "장착 해제" : "장착", enabled: _armory.RuneRank(_rune) > 0))
                _armory.ToggleRune(_rune);
        }

        private void DrawTreasure(Rect body)
        {
            if (!_chestReveal)
            {
                Image(new Rect(body.center.x - 129f, body.y + 7f, 258f, 213f), "RoyalChest", Color.white);
                Label(new Rect(body.x, body.y + 219f, body.width, 29f), $"보유한 상자 {_armory.Chests}개", _center, Gold);
                if (WorldButton(new Rect(body.center.x - 103f, body.y + 254f, 206f, 48f), "상자 열기", true, _armory.Chests > 0)
                    && _armory.OpenChest())
                {
                    _chestReveal = true;
                    _openedAt = Time.unscaledTime;
                    _sound.Effect();
                }
                return;
            }

            float elapsed = Time.unscaledTime - _openedAt;
            Image(new Rect(body.center.x - 195f, body.y + 42f, 390f, 233f), "Glow", new Color(1f, .62f, .18f, .79f));
            Image(new Rect(body.center.x - 87f, body.y + 114f, 174f, 137f), "OpenChest", Color.white);
            string[] icons = { "Coin", "Gem", "TrainingScroll", "RuneVoid" };
            int[] amounts = { ArmoryProfile.ChestGold, ArmoryProfile.ChestGems, ArmoryProfile.ChestManuals, ArmoryProfile.ChestShards };
            for (int i = 0; i < icons.Length; i++)
            {
                float p = Mathf.SmoothStep(0f, 1f, (elapsed - i * .12f) * 4f);
                if (p > 0f) RewardCard(new Rect(body.x + 69f + i * 130f, body.y + 16f + (1f - p) * 55f, 116f, 114f),
                    icons[i], $"+{amounts[i]}");
            }
            if (WorldButton(new Rect(body.center.x - 104f, body.y + 257f, 208f, 46f), "계속", true))
                _chestReveal = false;
        }

        private void DrawSkins(Rect body)
        {
            Image(new Rect(body.center.x - 104f, body.y + 120f, 208f, 103f), "DisplayPedestal", Color.white);
            Image(new Rect(body.center.x - 98f, body.y + 5f, 196f, 176f), Skins[_skin], Color.white);
            Label(new Rect(body.center.x - 106f, body.y + 222f, 212f, 26f), SkinNames[_skin], _center, Gold);
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? body.x + i * 109f : body.xMax - (4 - i) * 109f;
                Rect card = new(x, body.y + 72f, 103f, 157f);
                Panel(card, Ink, i == _skin ? Gold : Rim);
                Image(new Rect(card.x + 6f, card.y + 9f, 91f, 105f), Skins[i],
                    _armory.SkinUnlocked(i) ? Color.white : new Color(.62f, .63f, .72f));
                Label(new Rect(card.x, card.y + 116f, card.width, 34f), SkinNames[i], _center, Cream);
                if (Hit(card, true)) _skin = i;
            }
            bool have = _armory.SkinUnlocked(_skin);
            bool equipped = _armory.Skin == _skin;
            string label = equipped ? "적용 중" : have ? "스킨 적용" : $"스테이지 {_skin * 5}개 완료 시 잠금 해제";
            if (WorldButton(new Rect(body.center.x - 118f, body.y + 256f, 236f, 45f), label, true, have && !equipped))
                _armory.EquipSkin(_skin);
        }

        private void DrawAchievements(Rect body)
        {
            string[] names = { "침식체 300마리 처치", "첫 지역의 모든 스테이지에서 별 3개 획득", "타워 10회 강화", "모든 스테이지 완료" };
            for (int i = 0; i < names.Length; i++)
            {
                int current = _armory.AchievementCount(i);
                int goal = ArmoryProfile.AchievementTargets[i];
                var row = new Rect(body.x + 13f, body.y + i * 77f, 620f, 68f);
                Panel(row, new Color(.42f, .29f, .17f), Gold);
                Image(new Rect(row.x + 8f, row.y + 7f, 57f, 54f), "Trophy", Color.white);
                Label(new Rect(row.x + 76f, row.y + 6f, 365f, 23f), names[i], _body, Cream);
                Progress(new Rect(row.x + 75f, row.y + 34f, 297f, 24f), current, goal);
                Label(new Rect(row.x + 379f, row.y + 15f, 100f, 37f), $"보석 {20 + i * 10}", _center, Gold);
                if (WorldButton(new Rect(row.xMax - 133f, row.y + 13f, 118f, 41f),
                    _armory.AchievementClaimed(i) ? "수령 완료" : "보상 받기", true,
                    current >= goal && !_armory.AchievementClaimed(i)))
                    _armory.ClaimAchievement(i);
            }
        }

        private void DrawForge(Rect body)
        {
            RewardCard(new Rect(body.x + 36f, body.y + 23f, 163f, 190f), "ForgeSword", $"현재 +{_armory.Weapon}");
            Image(new Rect(body.center.x - 92f, body.y + 40f, 184f, 155f), "Anvil", Color.white);
            RewardCard(new Rect(body.xMax - 199f, body.y + 23f, 163f, 190f), "ForgeSword",
                $"강화 후 +{Mathf.Min(5, _armory.Weapon + 1)}");
            Label(new Rect(body.x, body.y + 215f, body.width, 29f),
                $"영웅 기본 피해 증가 · 골드 {_armory.ForgeGold} · 룬 조각 {_armory.ForgeShards}개", _center, Gold);
            bool max = _armory.Weapon == 5;
            if (WorldButton(new Rect(body.center.x - 103f, body.y + 255f, 206f, 45f),
                max ? "최대 강화" : "무기 강화", true, !max))
                _armoryMessage = _armory.Forge() ? "영웅 무기를 강화했습니다." : "강화 재료가 부족합니다.";
        }

        private void DrawTech(Rect body)
        {
            string[] names = { "궁수 사거리", "포격 범위", "빙결 지속 시간", "웨이브 완료 보너스" };
            string[] art = { "Archer", "ShellShot", "FrostShot", "CoinPouch" };
            var nodes = new Vector2[names.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i] = new Vector2(body.x + 81f + i * 159f, body.y + (i % 2 == 0 ? 99f : 147f));
                if (i > 0) DrawTrailSegment(nodes[i - 1], nodes[i - 1], nodes[i], nodes[i], _armory.ResearchUnlocked(i));
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                Vector2 center = nodes[i];
                Rect card = new(center.x - 42f, center.y - 42f, 84f, 84f);
                Circle(card, i == _tech ? Gold : Rim);
                Image(Inset(card, 10f), art[i], _armory.ResearchUnlocked(i) ? Color.white : new Color(.44f, .46f, .52f));
                Label(new Rect(center.x - 72f, center.y + 41f, 144f, 24f), names[i], _center, Cream);
                if (Hit(card, true)) _tech = i;
            }
            int rank = _armory.ResearchRank(_tech);
            Label(new Rect(body.x, body.y + 229f, body.width, 25f),
                $"{names[_tech]} · Lv.{rank}/5", _center, Gold);
            bool available = rank < 5 && _armory.ResearchUnlocked(_tech);
            if (WorldButton(new Rect(body.center.x - 109f, body.y + 261f, 218f, 43f),
                rank == 5 ? "연구 완료" : available ? $"연구 · 골드 {_armory.ResearchCost(_tech)}" : "이전 단계 연구 필요", true, available))
                _armoryMessage = _armory.Research(_tech) ? "연구가 완료되었습니다." : "골드가 부족합니다.";
        }
    }
}
