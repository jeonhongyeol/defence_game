using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    internal sealed partial class ArmoryProfile
    {
        private sealed partial class Record
        {
            public int questDay, questKills, questUpgrades, questWins, questClaims;
            public int totalKills, highestWave, mailClaims, totalUpgrades, achievementClaims;
            public int skin, weapon;
            public int[] research = new int[4];
            public bool autoWave;
            public int[] battleTimes = new int[100];
            public List<string> discovered = new();
            public int shards, chests, runeMask, quickDay;
            public int seasonRewardsClaimed;
            public int[] runeRanks = new int[6];
            public long patrolTick;
            public string nickname = "별빛 수호자";
            public bool musicOff, effectsOff, noticesOff, lowEffects;
        }

        internal static readonly int[] QuestTargets = { 30, 3, 2 };
        private static readonly int[] QuestPoints = { 35, 30, 35 };
        internal const int PatrolLimit = 720;
        internal const int RuneCost = 4;

        internal string Nickname => _record.nickname;
        internal int TotalKills => _record.totalKills;
        internal int HighestWave => _record.highestWave;
        private int _campaignShards;
        internal int Shards => Mathf.Max(0, _campaignShards + _record.shards);
        internal int Chests => _record.chests;
        internal bool Music => !_record.musicOff;
        internal bool Effects => !_record.effectsOff;
        internal bool Notices => !_record.noticesOff;
        internal bool LowEffects => _record.lowEffects;
        internal bool AutoWave => _record.autoWave;
        internal void ToggleAutoWave() { _record.autoWave = !_record.autoWave; Save(); }
        internal const int MaxWeaponRank = 5;
        internal int Weapon => Mathf.Clamp(_record.weapon, 0, MaxWeaponRank);
        internal int ForgeGold => 180 + Weapon * 100;
        internal int ForgeShards => 2 + Weapon;
        internal bool Forge()
        {
            if (Weapon >= MaxWeaponRank || Gold < ForgeGold || Shards < ForgeShards) return false;
            _record.goldAdjustment -= ForgeGold;
            _record.shards -= ForgeShards;
            _record.weapon++;
            Save();
            return true;
        }

        internal int Skin => Mathf.Clamp(_record.skin, 0, 3);
        internal bool SkinUnlocked(int index) => index == 0 || StagesCleared >= index * 5;
        internal void EquipSkin(int index)
        {
            if (!SkinUnlocked(index)) return;
            _record.skin = index;
            Save();
        }

        internal int ResearchRank(int index) => Mathf.Clamp(_record.research[index], 0, 5);
        internal bool ResearchUnlocked(int index) => index == 0 || ResearchRank(index - 1) > 0;
        internal int ResearchCost(int index) => 120 + index * 50 + ResearchRank(index) * 60;
        internal bool Research(int index)
        {
            int cost = ResearchCost(index);
            if (!ResearchUnlocked(index) || ResearchRank(index) >= 5 || Gold < cost) return false;
            _record.goldAdjustment -= cost;
            _record.research[index]++;
            Save();
            return true;
        }

        internal static readonly int[] AchievementTargets = { 300, 10, 10, 100 };
        internal int AchievementCount(int index)
        {
            if (index == 0) return TotalKills;
            if (index == 2) return _record.totalUpgrades;
            if (index == 3) return StagesCleared;
            int threeStars = 0;
            for (int stage = 0; stage < Campaign.StagesPerChapter; stage++)
                if (Campaign.Stars(stage) == 3) threeStars++;
            return threeStars;
        }

        internal bool AchievementClaimed(int index) => (_record.achievementClaims & (1 << index)) != 0;
        internal bool ClaimAchievement(int index)
        {
            if (AchievementClaimed(index) || AchievementCount(index) < AchievementTargets[index]) return false;
            _record.achievementClaims |= 1 << index;
            _record.gemAdjustment += 20 + index * 10;
            Save();
            return true;
        }
        internal int TotalStars { get; private set; }
        internal int StagesCleared { get; private set; }
        internal int RuneSetBonus => (_record.runeMask & 63) == 63 ? 1 : 0;

        internal static int StageShardReward(int stage) =>
            (stage + 1) % Campaign.StagesPerChapter == 0 ? 4 : 2;

        internal const int SeasonMilestoneCount = 6;
        private static readonly int[] SeasonMilestones = { 3, 9, 18, 30, 48, 70 };

        internal static int SeasonStarGoal(int step, bool bonus) => SeasonMilestones[step] + (bonus ? 6 : 0);
        internal static int SeasonRewardAmount(int step, bool bonus) => bonus ? 4 + step * 3 : 100 + step * 75;
        internal bool SeasonRewardClaimed(int step, bool bonus) =>
            (_record.seasonRewardsClaimed & (1 << (step + (bonus ? SeasonMilestoneCount : 0)))) != 0;

        internal bool ClaimSeasonReward(int step, bool bonus)
        {
            if (step < 0 || step >= SeasonMilestoneCount || TotalStars < SeasonStarGoal(step, bonus) ||
                SeasonRewardClaimed(step, bonus)) return false;

            _record.seasonRewardsClaimed |= 1 << (step + (bonus ? SeasonMilestoneCount : 0));
            int amount = SeasonRewardAmount(step, bonus);
            if (bonus) _record.gemAdjustment += amount;
            else _record.goldAdjustment += amount;
            Save();
            return true;
        }

        private void InitializeProgress()
        {
            if (_record.battleTimes == null || _record.battleTimes.Length != Campaign.Stages.Length)
                _record.battleTimes = new int[Campaign.Stages.Length];
            _record.discovered ??= new List<string>();
            if (_record.research == null || _record.research.Length != 4) _record.research = new int[4];
            if (_record.runeRanks == null || _record.runeRanks.Length != 6) _record.runeRanks = new int[6];
            if (string.IsNullOrWhiteSpace(_record.nickname)) _record.nickname = "별빛 수호자";
            RefreshCampaignProgress();
            if (_record.patrolTick <= 0)
            {
                _record.patrolTick = DateTime.UtcNow.Ticks;
                Save();
            }
            ResetQuests();
        }

        private void RefreshCampaignProgress()
        {
            StagesCleared = TotalStars = _campaignShards = 0;
            for (int i = 0; i < Campaign.Stages.Length; i++)
            {
                int stars = Campaign.Stars(i);
                if (stars > 0)
                {
                    StagesCleared++;
                    _campaignShards += StageShardReward(i);
                }
                TotalStars += stars;
            }
        }

        private void ResetQuests()
        {
            if (Today <= _record.questDay) return;
            _record.questDay = Today;
            _record.questKills = _record.questUpgrades = _record.questWins = _record.questClaims = 0;
        }

        internal int QuestCount(int index)
        {
            ResetQuests();
            return index == 0 ? _record.questKills : index == 1 ? _record.questUpgrades : _record.questWins;
        }

        internal bool QuestClaimed(int index) => (_record.questClaims & (1 << index)) != 0;
        internal int QuestScore
        {
            get
            {
                ResetQuests();
                int points = 0;
                for (int i = 0; i < QuestPoints.Length; i++)
                    if (QuestClaimed(i)) points += QuestPoints[i];
                return points;
            }
        }

        internal bool ClaimQuest(int index)
        {
            if (QuestCount(index) < QuestTargets[index] || QuestClaimed(index)) return false;
            _record.questClaims |= 1 << index;
            _record.goldAdjustment += 60 + index * 20;
            _record.shards++;
            Save();
            return true;
        }

        internal bool ClaimQuestChest()
        {
            if (QuestScore != 100 || QuestClaimed(3)) return false;
            _record.questClaims |= 1 << 3;
            _record.chests++;
            Save();
            return true;
        }

        internal void TrackDefeat()
        {
            ResetQuests();
            _record.questKills++;
            _record.totalKills++;
        }

        internal void TrackUpgrade()
        {
            ResetQuests();
            _record.questUpgrades++;
            _record.totalUpgrades++;
            Save();
        }

        internal void TrackWave(int wave)
        {
            _record.highestWave = Mathf.Max(_record.highestWave, wave);
            Save();
        }

        internal void TrackWin(int stage, int stars, int previousStars, float combatSeconds)
        {
            ResetQuests();
            _record.questWins++;
            RefreshCampaignProgress();
            int elapsed = Mathf.Max(1, Mathf.CeilToInt(combatSeconds * 10f));
            int previous = BattleTime(stage);
            if (stars > previousStars || (stars == previousStars && (previous == 0 || elapsed < previous)))
                _record.battleTimes[stage] = elapsed;
            Save();
        }

        internal int BattleTime(int stage) => _record.battleTimes[stage];

        internal void DiscoverEnemy(string key)
        {
            if (_record.discovered.Contains(key)) return;
            _record.discovered.Add(key);
            Save();
        }

        internal bool HasDiscovered(string key) => _record.discovered.Contains(key);

        internal const int NicknameLimit = 18;

        internal bool TryRename(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            string normalized;
            try
            {
                normalized = name.Trim().Normalize(NormalizationForm.FormC);
            }
            catch (ArgumentException)
            {
                return false;
            }
            if (StringInfo.ParseCombiningCharacters(normalized).Length > NicknameLimit) return false;
            foreach (char c in normalized)
                if (char.IsControl(c) || c == '\u2028' || c == '\u2029') return false;

            _record.nickname = normalized;
            Save();
            return true;
        }

        internal void UpdateSettings(bool music, bool effects, bool notices, bool lowEffects)
        {
            _record.musicOff = !music;
            _record.effectsOff = !effects;
            _record.noticesOff = !notices;
            _record.lowEffects = lowEffects;
            Save();
        }

        internal bool MailAvailable(int index) => index == 0 || StagesCleared >= (index == 1 ? 10 : 100);
        internal bool MailClaimed(int index) => (_record.mailClaims & (1 << index)) != 0;

        internal bool ClaimMail(int index)
        {
            if (!MailAvailable(index) || MailClaimed(index)) return false;
            _record.mailClaims |= 1 << index;
            _record.goldAdjustment += MailGold(index);
            _record.gemAdjustment += MailGems(index);
            if (index == 2) _record.chests += 2;
            Save();
            return true;
        }

        internal static int MailGold(int index) => index == 0 ? 220 : index == 1 ? 500 : 1500;
        internal static int MailGems(int index) => index == 0 ? 10 : index == 1 ? 20 : 60;

        internal int PatrolMinutes => (int)Math.Min(PatrolLimit,
            Math.Max(0, (DateTime.UtcNow.Ticks - _record.patrolTick) / TimeSpan.TicksPerMinute));
        internal bool CanQuickPatrol => Gems >= 3 && Today > _record.quickDay;
        internal static int PatrolGold(int minutes) => minutes * 2;
        internal static int PatrolShards(int minutes) => minutes / 45;
        internal static int PatrolGems(int minutes) => minutes / 120;
        internal static int PatrolChests(int minutes) => minutes / 240;

        internal bool ClaimPatrol(bool quick)
        {
            int minutes = quick ? 60 : PatrolMinutes;
            if (quick ? !CanQuickPatrol : minutes < 1) return false;
            if (quick)
            {
                _record.quickDay = Today;
                _record.gemAdjustment -= 3;
            }
            else
            {
                _record.patrolTick = DateTime.UtcNow.Ticks;
            }
            _record.goldAdjustment += PatrolGold(minutes);
            _record.gemAdjustment += PatrolGems(minutes);
            _record.shards += PatrolShards(minutes);
            _record.chests += PatrolChests(minutes);
            Save();
            return true;
        }

        internal const int ChestGold = 480, ChestGems = 12, ChestManuals = 1, ChestShards = 4;
        internal bool OpenChest()
        {
            if (Chests <= 0) return false;
            _record.chests--;
            _record.goldAdjustment += ChestGold;
            _record.gemAdjustment += ChestGems;
            _record.manuals += ChestManuals;
            _record.shards += ChestShards;
            Save();
            return true;
        }

        internal int RuneRank(int index) => Mathf.Clamp(_record.runeRanks[index], 0, 3);
        internal int RuneBonus(int index) => (_record.runeMask & (1 << index)) == 0 ? 0 : RuneRank(index);
        internal bool FuseRune(int index)
        {
            int rank = RuneRank(index);
            if (Shards < RuneCost || rank >= 3) return false;
            _record.shards -= RuneCost;
            _record.runeRanks[index] = rank + 1;
            if (rank == 0) _record.runeMask |= 1 << index;
            Save();
            return true;
        }

        internal void ToggleRune(int index)
        {
            if (RuneRank(index) == 0) return;
            _record.runeMask ^= 1 << index;
            Save();
        }

        internal bool BuyBoosters(int cost)
        {
            if (Gold < cost) return false;
            _record.goldAdjustment -= cost;
            Save();
            return true;
        }

        internal void Flush() => Save();
    }
}
