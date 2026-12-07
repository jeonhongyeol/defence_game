using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private readonly List<BloomEntity> _meteorTargets = new();

        private void DrawPreparation(Rect body)
        {
            var stage = Campaign.Stages[_selectedStage];
            Rect left = new(body.x + 3f, body.y, 315f, 262f);
            Rect right = new(body.x + 330f, body.y, 313f, 262f);
            WorldFrame(left);
            WorldFrame(right);
            var map = new Rect(left.x + 13f, left.y + 14f, 289f, 150f);
            Image(map, Campaign.Backdrop(_selectedStage), Color.white, ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(Inset(map, 6f), RoutePreview(_selectedStage), ScaleMode.StretchToFill, true);
            var threats = new HashSet<string>();
            foreach (var wave in stage.Waves)
                foreach (var group in wave.groups)
                {
                    string art = BossBloomBehaviour.Artwork(group.bossType) ??
                        BloomEntity.ArtworkFor(group.bloomType, _selectedStage, group.isCamo);
                    if (threats.Count >= 5 || !threats.Add(art)) continue;
                    Rect icon = new(map.x + 9f + (threats.Count - 1) * 47f, map.yMax - 48f, 41f, 41f);
                    Panel(icon, Ink, Gold);
                    Image(Inset(icon, 4f), art, Color.white);
                }
            Label(new Rect(left.x + 8f, left.y + 166f, 299f, 25f), stage.Title, _center, Gold);
            Label(new Rect(left.x + 14f, left.y + 195f, 287f, 30f), stage.Objective, _center, Cream);
            DrawStars(new Rect(left.center.x - 45f, left.y + 225f, 90f, 27f), Campaign.Stars(_selectedStage));

            Label(new Rect(right.x + 9f, right.y + 9f, 295f, 23f), "출전 영웅과 수호자", _center, Gold);
            Image(new Rect(right.x + 11f, right.y + 39f, 58f, 65f), CurrentHeroArt(), Color.white);
            int slot = 0;
            for (int i = 0; i < TowerTypes.Length; i++)
            {
                if (!_armory.IsEquipped(i)) continue;
                var card = new Rect(right.x + 78f + slot++ * 53f, right.y + 44f, 48f, 55f);
                Panel(card, TowerColors[i], Rim);
                Image(Inset(card, 3f), ArmoryTowerArt(i), Color.white);
            }
            if (WorldButton(new Rect(right.x + 13f, right.y + 108f, 137f, 30f), "영웅 변경"))
            {
                _returnToPrep = true;
                _summonPage = SummonPage.Roster;
                _worldPanel = WorldPanel.Summon;
            }
            if (WorldButton(new Rect(right.x + 162f, right.y + 108f, 137f, 30f), "타워 편성"))
            {
                _returnToPrep = true;
                _worldPanel = WorldPanel.Towers;
            }

            Label(new Rect(right.x + 11f, right.y + 145f, 291f, 21f), "부스터", _center, Gold);
            int cost = 0;
            for (int i = 0; i < BoosterNames.Length; i++)
            {
                int mask = 1 << i;
                bool selected = (_plannedBoosters & mask) != 0;
                var card = new Rect(right.x + 14f + i * 96f, right.y + 168f, 90f, 83f);
                Panel(card, selected ? Green : Ink, selected ? Gold : Rim);
                Image(new Rect(card.x + 21f, card.y + 5f, 48f, 36f), BoosterArt[i], Color.white);
                Label(new Rect(card.x + 4f, card.y + 42f, card.width - 8f, 18f), BoosterNames[i], _center, Cream);
                Label(new Rect(card.x + 4f, card.y + 61f, card.width - 8f, 17f), $"{BoosterCost[i]} 골드", _center, Gold);
                if (Hit(card, true)) _plannedBoosters ^= mask;
                if ((_plannedBoosters & mask) != 0) cost += BoosterCost[i];
            }

            if (WorldButton(new Rect(body.x + 8f, body.y + 274f, 151f, 42f), "스테이지 정보"))
                _worldPanel = WorldPanel.Stage;
            if (WorldButton(new Rect(body.xMax - 258f, body.y + 274f, 251f, 42f),
                cost == 0 ? "전투 시작" : $"전투 시작 · 골드 {cost}", true))
            {
                if (_selectedStage > Campaign.LastUnlocked) return;
                if (!_armory.BuyBoosters(cost))
                {
                    _armoryMessage = "부스터에 필요한 작전실 골드가 부족합니다.";
                    return;
                }
                _requestedBoosters = _plannedBoosters;
                OpenStage(_selectedStage);
            }
        }

        private void DrawBattleBoosters(BattleLayout hud)
        {
            if (_availableBoosters == 0) return;
            bool active = _spawner.IsSpawning && !_game.IsPaused && _spawner.WarningBoss == BossType.None &&
                BloomEntity.ActiveBlooms.Count > 0;
            for (int i = 1; i <= 2; i++)
            {
                int mask = 1 << i;
                if ((_availableBoosters & mask) == 0) continue;
                var token = new Rect(85f + i * 54f, hud.Height - 134f, 46f, 43f);
                Panel(token, Ink, Gold);
                Image(Inset(token, 4f), BoosterArt[i], active ? Color.white : Rim);
                if (!Hit(token, active)) continue;
                _availableBoosters &= ~mask;
                if (i == 1)
                {
                    foreach (var bloom in BloomEntity.ActiveBlooms)
                        bloom.ApplySlow(0f, 3.5f);
                    _sound.Play(SoundCue.Ice, _heroPosition.x);
                    _art.FrostNova(_heroPosition, 3.6f);
                }
                else
                {
                    _meteorTargets.Clear();
                    _meteorTargets.AddRange(BloomEntity.ActiveBlooms);
                    foreach (var bloom in _meteorTargets)
                        if (bloom != null && bloom.gameObject.activeInHierarchy)
                            bloom.TakeDamage(16, DamageType.Fire);
                    _sound.Play(SoundCue.Cannon, _heroPosition.x);
                    _art.Impact(_heroPosition, BattleArt.AttackColor(DamageType.Fire), 4f);
                }
            }
        }
    }
}
