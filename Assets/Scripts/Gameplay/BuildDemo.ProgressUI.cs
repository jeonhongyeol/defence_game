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

        private void DrawInventory(Rect body)
        {
            var equipment = new Rect(body.x + 3f, body.y, 301f, 268f);
            var materials = new Rect(body.x + 315f, body.y, 328f, 268f);
            WorldFrame(equipment);
            WorldFrame(materials);
            Label(new Rect(equipment.x, equipment.y + 8f, equipment.width, 25f), "장비와 룬", _heading, Gold);
            Label(new Rect(materials.x, materials.y + 8f, materials.width, 25f), "강화 재료와 상자", _heading, Gold);

            var weapon = new Rect(equipment.x + 13f, equipment.y + 39f, 275f, 68f);
            PaintedCard(weapon, new Color(.81f, .48f, .20f));
            Image(new Rect(weapon.x + 7f, weapon.y + 5f, 62f, 58f), "ForgeSword", Color.white);
            Label(new Rect(weapon.x + 73f, weapon.y + 8f, 128f, 22f),
                $"영웅 공용 무기 +{_armory.Weapon}", _body, Gold);
            Label(new Rect(weapon.x + 73f, weapon.y + 33f, 128f, 21f),
                $"장착 중 · 피해 +{_armory.Weapon}", _body, Cream);
            if (WorldButton(new Rect(weapon.xMax - 71f, weapon.y + 18f, 63f, 31f), "강화", true))
                OpenInventorySection(WorldPanel.Forge);

            for (int i = 0; i < Runes.Length; i++)
            {
                int rank = _armory.RuneRank(i);
                var slot = new Rect(equipment.x + 13f + i % 3 * 93f, equipment.y + 116f + i / 3 * 56f, 88f, 52f);
                PaintedCard(slot, new Color(.32f, .44f, .66f), _armory.RuneBonus(i) > 0);
                Image(new Rect(slot.x + 3f, slot.y + 8f, 33f, 36f), Runes[i], rank > 0 ? Color.white : Rim);
                Label(new Rect(slot.x + 34f, slot.y + 6f, 51f, 18f), RuneNames[i], _center, Cream);
                Label(new Rect(slot.x + 34f, slot.y + 24f, 51f, 20f),
                    rank == 0 ? "미보유" : $"Lv.{rank}", _center, rank == 0 ? Rim : Gold);
                if (Hit(slot, true))
                {
                    _rune = i;
                    OpenInventorySection(WorldPanel.Runes);
                }
            }
            Label(new Rect(equipment.x + 8f, equipment.y + 232f, 285f, 23f), "룬을 누르면 합성·장착 화면으로 이동합니다.", _center, Cream);

            RewardCard(new Rect(materials.x + 12f, materials.y + 43f, 98f, 103f), "RuneLight", $"{_armory.Shards:N0}개");
            RewardCard(new Rect(materials.x + 115f, materials.y + 43f, 98f, 103f), "TrainingScroll", $"{_armory.Manuals:N0}장");
            RewardCard(new Rect(materials.x + 218f, materials.y + 43f, 98f, 103f), "RoyalChest", $"{_armory.Chests:N0}개");
            Label(new Rect(materials.x + 12f, materials.y + 151f, 98f, 20f), "룬 조각", _center, Gold);
            Label(new Rect(materials.x + 115f, materials.y + 151f, 98f, 20f), "타워 교본", _center, Gold);
            Label(new Rect(materials.x + 218f, materials.y + 151f, 98f, 20f), "보물 상자", _center, Gold);
            Label(new Rect(materials.x + 12f, materials.y + 179f, 304f, 21f),
                "첫 클리어 +2개 · 지역 마지막 스테이지 +4개", _center, Cream);
            if (WorldButton(new Rect(materials.x + 18f, materials.y + 213f, 138f, 36f), "순찰 보상"))
                OpenInventorySection(WorldPanel.Patrol);
            if (WorldButton(new Rect(materials.x + 173f, materials.y + 213f, 138f, 36f), "상자 열기", true))
            {
                _chestReveal = false;
                OpenInventorySection(WorldPanel.Treasure);
            }
        }

        private void OpenInventorySection(WorldPanel panel)
        {
            if (_worldPanel == WorldPanel.Inventory) _inventorySection = panel;
            _armoryMessage = null;
            _worldPanel = panel;
        }

        private void DrawForge(Rect body)
        {
            int rank = _armory.Weapon;
            bool max = rank >= ArmoryProfile.MaxWeaponRank;
            bool hasGold = _armory.Gold >= _armory.ForgeGold;
            bool hasShards = _armory.Shards >= _armory.ForgeShards;
            RewardCard(new Rect(body.x + 36f, body.y + 10f, 163f, 162f), "ForgeSword", $"현재 +{rank}");
            Image(new Rect(body.center.x - 82f, body.y + 20f, 164f, 137f), "Anvil", Color.white);
            RewardCard(new Rect(body.xMax - 199f, body.y + 10f, 163f, 162f), "ForgeSword",
                max ? "최대 강화" : $"강화 후 +{rank + 1}");

            Label(new Rect(body.x, body.y + 175f, body.width, 25f), max ? "공용 무기를 최대 단계까지 강화했습니다." :
                $"영웅 기본 피해 +1 · 골드 {_armory.Gold:N0} / {_armory.ForgeGold:N0} · 룬 조각 {_armory.Shards:N0} / {_armory.ForgeShards:N0}",
                _center, Gold);
            if (!max && !hasShards)
                Label(new Rect(body.x, body.y + 205f, body.width, 21f),
                    "룬 조각은 첫 클리어, 일일 퀘스트, 순찰, 보물 상자에서 얻을 수 있습니다.", _center, Cream);
            else if (!max && !hasGold)
                Label(new Rect(body.x, body.y + 205f, body.width, 21f), "골드가 부족합니다.", _center, Cream);

            if (WorldButton(new Rect(body.center.x - 217f, body.y + 240f, 132f, 43f), "인벤토리"))
                OpenInventory(WorldPanel.Forge);
            if (WorldButton(new Rect(body.center.x - 74f, body.y + 240f, 148f, 43f), "무기 강화", true,
                !max && hasGold && hasShards) && _armory.Forge())
                _armoryMessage = "영웅 무기를 강화했습니다.";
            if (WorldButton(new Rect(body.center.x + 85f, body.y + 240f, 132f, 43f), "일일 퀘스트"))
            {
                _inventorySection = WorldPanel.None;
                _armoryMessage = null;
                _worldPanel = WorldPanel.Missions;
            }
        }

        private void DrawTech(Rect body)
        {
            string[] names = { "궁수 사거리", "포격 범위", "빙결 지속 시간", "웨이브 완료 보너스" };
            string[] art = { "Archer", "ShellShot", "FrostShot", "CoinPouch" };
            var nodes = new Vector2[names.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i] = new Vector2(body.x + 81f + i * 159f, body.y + (i % 2 == 0 ? 99f : 147f));
                if (i > 0)
                {
                    Vector2 from = nodes[i - 1], to = nodes[i];
                    float x = (from.x + to.x) * .5f;
                    Color line = !_armory.ResearchUnlocked(i) ? new Color(.33f, .26f, .21f) :
                        i == _tech ? new Color(.35f, .89f, 1f) : Gold;
                    Fill(new Rect(from.x, from.y - 3f, x - from.x + 3f, 6f), line, 3f);
                    Fill(new Rect(x - 3f, Mathf.Min(from.y, to.y) - 3f, 6f, Mathf.Abs(from.y - to.y) + 6f), line, 3f);
                    Fill(new Rect(x - 3f, to.y - 3f, to.x - x + 3f, 6f), line, 3f);
                }
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                Vector2 center = nodes[i];
                Rect card = new(center.x - 42f, center.y - 42f, 84f, 84f);
                bool open = _armory.ResearchUnlocked(i);
                if (i == _tech && !_armory.LowEffects)
                    Image(Inset(card, -18f), "Glow", new Color(.35f, .79f, 1f, .74f));
                Circle(card, i == _tech ? Gold : open ? Cream : Rim);
                Image(Inset(card, 10f), art[i], open ? Color.white : new Color(.44f, .46f, .52f));
                if (!open)
                    Label(new Rect(card.x + 11f, card.yMax - 26f, card.width - 22f, 19f), "잠김", _center, Cream);
                Label(new Rect(center.x - 72f, center.y + 41f, 144f, 24f), names[i], _center, Cream);
                if (Hit(card, true)) _tech = i;
            }
            int rank = _armory.ResearchRank(_tech);
            var detail = new Rect(body.x + 15f, body.y + 218f, body.width - 30f, 83f);
            WorldFrame(detail);
            Image(new Rect(detail.x + 12f, detail.y + 12f, 59f, 59f), art[_tech], Color.white);
            Label(new Rect(detail.x + 79f, detail.y + 11f, 291f, 26f), $"{names[_tech]} · Lv.{rank}/5", _body, Gold);
            string[] effects = { "레벨당 사거리 +0.2", "레벨당 폭발 범위 +12%", "레벨당 빙결 시간 +0.25초", "레벨당 웨이브 보상 +12골드" };
            Label(new Rect(detail.x + 79f, detail.y + 40f, 291f, 23f), effects[_tech], _body, Cream);
            bool available = rank < 5 && _armory.ResearchUnlocked(_tech);
            if (WorldButton(new Rect(detail.xMax - 224f, detail.y + 19f, 209f, 44f),
                rank == 5 ? "연구 완료" : available ? $"연구 · 골드 {_armory.ResearchCost(_tech)}" : "이전 단계 연구 필요", true, available))
                _armoryMessage = _armory.Research(_tech) ? "연구가 완료되었습니다." : "골드가 부족합니다.";
        }
    }
}
