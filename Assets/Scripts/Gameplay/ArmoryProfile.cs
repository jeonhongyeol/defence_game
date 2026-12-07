using System;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    internal sealed partial class ArmoryProfile
    {
        internal const int MaxTowerRank = 5;
        internal const int MaxHeroRank = 10;
        internal const int SummonCost = 20;
        private const string SaveKey = "AG_ArmoryProfile_1";
        private readonly Record _record;
        private readonly int _campaignGold;
        private readonly int _campaignGems;

        [Serializable]
        private sealed partial class Record
        {
            public int goldAdjustment;
            public int gemAdjustment;
            public int manuals;
            public int summonCount;
            public int selectedHero;
            public bool starterClaimed;
            public int lastDailyDay;
            public int dailyClaims;
            public int activeMask = 15;
            public int[] ranks = { 1, 1, 1, 1 };
            public int[] heroRanks = { 1, 1, 1, 1 };
        }

        internal int Gold => Mathf.Max(0, _campaignGold + _record.goldAdjustment);
        internal int Gems => Mathf.Max(0, _campaignGems + _record.gemAdjustment);
        internal int Manuals => _record.manuals;
        internal int SummonCount => _record.summonCount;
        internal HeroId SelectedHero => (HeroId)_record.selectedHero;
        internal bool StarterClaimed => _record.starterClaimed;
        internal bool CanClaimDaily => Today > _record.lastDailyDay;
        internal int DailyClaimedThisCycle => _record.dailyClaims == DailyPrizes.Length && CanClaimDaily ? 0 : _record.dailyClaims;
        private static int Today => (int)(DateTime.Today.Ticks / TimeSpan.TicksPerDay);

        internal readonly struct DailyPrize
        {
            public readonly int Gold, Gems, Manuals;
            public readonly string Image, Caption;

            public DailyPrize(int gold, int gems, int manuals, string image, string caption)
            {
                Gold = gold;
                Gems = gems;
                Manuals = manuals;
                Image = image;
                Caption = caption;
            }
        }

        private static readonly DailyPrize[] DailyPrizes =
        {
            new(100, 0, 0, "Coin", "골드 100"),
            new(0, 5, 0, "Gem", "보석 5"),
            new(0, 0, 1, "TrainingScroll", "교본 1장"),
            new(300, 0, 0, "CoinPouch", "골드 300"),
            new(0, 10, 0, "Gem", "보석 10"),
            new(0, 0, 2, "TrainingScroll", "교본 2장"),
            new(500, 20, 2, "DailyGrand", "골드 500 · 보석 20 · 교본 2장")
        };

        internal static DailyPrize PrizeFor(int index) => DailyPrizes[index];

        internal bool ClaimDaily()
        {
            int day = Today;
            if (day <= _record.lastDailyDay) return false;
            int index = _record.dailyClaims % DailyPrizes.Length;
            DailyPrize prize = DailyPrizes[index];
            _record.goldAdjustment += prize.Gold;
            _record.gemAdjustment += prize.Gems;
            _record.manuals += prize.Manuals;
            _record.dailyClaims = index + 1;
            _record.lastDailyDay = day;
            Save();
            return true;
        }

        internal ArmoryProfile()
        {
            _record = Load();
            InitializeProgress();
            if (_record.ranks == null || _record.ranks.Length != 4) _record.ranks = new[] { 1, 1, 1, 1 };
            if (_record.heroRanks == null || _record.heroRanks.Length != 4) _record.heroRanks = new[] { 1, 1, 1, 1 };
            _record.manuals = Mathf.Max(0, _record.manuals);
            _record.dailyClaims = Mathf.Clamp(_record.dailyClaims, 0, DailyPrizes.Length);
            _record.summonCount = Mathf.Max(0, _record.summonCount);
            _record.activeMask &= 15;
            if (_record.activeMask == 0) _record.activeMask = 15;
            _record.selectedHero = Mathf.Clamp(_record.selectedHero, 0, Mathf.Min(3, _record.summonCount));
            _campaignGold = 750;
            _campaignGems = 40;
            for (int i = 0; i < Campaign.Stages.Length; i++)
            {
                int stars = Campaign.Stars(i);
                if (stars > 0) _campaignGold += 110;
                _campaignGems += stars * 6;
            }
        }

        internal int HeroRank(int hero) => Mathf.Clamp(_record.heroRanks[hero], 1, MaxHeroRank);
        internal int HeroUpgradeCost(int hero) => 180 + (HeroRank(hero) - 1) * 90;

        internal bool UpgradeHero(int hero)
        {
            if ((uint)hero >= (uint)_record.heroRanks.Length || !IsHeroUnlocked(hero) ||
                HeroRank(hero) >= MaxHeroRank || Gold < HeroUpgradeCost(hero)) return false;

            _record.goldAdjustment -= HeroUpgradeCost(hero);
            _record.heroRanks[hero] = HeroRank(hero) + 1;
            Save();
            return true;
        }

        internal int Rank(int tower) => Mathf.Clamp(_record.ranks[tower], 1, MaxTowerRank);
        internal int UpgradeCost(int tower) => 110 + Rank(tower) * 65;
        internal bool IsEquipped(int tower) => (_record.activeMask & (1 << tower)) != 0;
        internal bool IsHeroUnlocked(int index) => index <= _record.summonCount;
        internal bool CanToggleTower(int tower) => !IsEquipped(tower) || _record.activeMask != (1 << tower);

        internal bool ToggleTower(int tower)
        {
            if (!CanToggleTower(tower)) return false;
            _record.activeMask ^= 1 << tower;
            Save();
            return true;
        }

        internal bool Upgrade(int tower)
        {
            int cost = UpgradeCost(tower);
            if (Rank(tower) >= MaxTowerRank || (Manuals <= 0 && Gold < cost)) return false;
            if (Manuals > 0) _record.manuals--;
            else _record.goldAdjustment -= cost;
            _record.ranks[tower] = Rank(tower) + 1;
            TrackUpgrade();
            return true;
        }

        internal void SetHero(int index)
        {
            if (index < 0 || index > 3 || !IsHeroUnlocked(index)) return;
            _record.selectedHero = index;
            Save();
        }

        internal bool Summon(int quantity)
        {
            int cost = quantity == 1 ? SummonCost : quantity == 10 ? SummonCost * 9 : 0;
            if (cost == 0 || Gems < cost) return false;
            int manualCount = quantity - Mathf.Min(quantity, Mathf.Max(0, 3 - SummonCount));
            _record.gemAdjustment -= cost;
            _record.summonCount += quantity;
            _record.manuals += manualCount;
            Save();
            return true;
        }

        internal bool Exchange(int goldCost, int gemCost, int goldReward, int gemReward, int manuals, bool starter, int chests = 0)
        {
            if (Gold < goldCost || Gems < gemCost || (starter && StarterClaimed)) return false;
            _record.goldAdjustment += goldReward - goldCost;
            _record.gemAdjustment += gemReward - gemCost;
            _record.manuals += manuals;
            _record.starterClaimed |= starter;
            _record.chests += chests;
            Save();
            return true;
        }

        private static Record Load()
        {
            string stored = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(stored)) return new Record();
            try
            {
                return JsonUtility.FromJson<Record>(stored) ?? new Record();
            }
            catch (ArgumentException)
            {
                return new Record();
            }
        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_record));
            PlayerPrefs.Save();
        }
    }
}
