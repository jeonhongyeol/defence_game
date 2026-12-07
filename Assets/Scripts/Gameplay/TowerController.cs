using System.Collections.Generic;
using AstralGuardians.Core;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public enum TargetPriority { First, Last, Strong, Close }
    public enum TowerArchetype { Archer, Boomerang, Cannon, IceMage, Wizard }

    public class TowerController : MonoBehaviour
    {
        public static readonly List<TowerController> ActiveTowers = new();

        [Header("타워 기본 스탯")]
        public TowerArchetype archetype = TowerArchetype.Archer;
        public string towerNameKey = "TOWER_ARCHER_NAME";
        public int baseCost = 250;
        public float attackRange = 3.8f;
        public float fireInterval = 0.85f;
        public int damage = 1;
        public int pierceCount = 2;
        public float splashRadius = 1.4f;
        public bool canDetectCamo = false;

        [Header("3갈래 업그레이드 상태 (최대 5티어, 2경로 제한)")]
        public int[] pathTiers = new int[3] { 0, 0, 0 };
        public int[] nextUpgradeCosts = new int[3] { 300, 350, 280 };
        public int PopCount { get; private set; }
        public int TotalInvestedGold { get; private set; }
        public TargetPriority Priority { get; private set; } = TargetPriority.First;

        private float _cooldown;
        private float _jammedUntil;
        private float _slowedUntil;
        private float _boostedUntil;
        private float _boostIntervalMultiplier = 1f;

        internal void Jam(float duration)
        {
            _jammedUntil = Mathf.Max(_jammedUntil, Time.time + duration);
        }

        internal void SlowAttacks(float duration)
        {
            _slowedUntil = Mathf.Max(_slowedUntil, Time.time + duration);
        }

        private void OnEnable()
        {
            ActiveTowers.Add(this);
            TotalInvestedGold = baseCost;
        }

        private void OnDisable() => ActiveTowers.Remove(this);

        internal void BoostAttacks(float intervalMultiplier, float duration)
        {
            _boostIntervalMultiplier = intervalMultiplier;
            _boostedUntil = Mathf.Max(_boostedUntil, Time.time + duration);
        }

        private void Update()
        {
            if (Time.timeScale == 0f || Time.time < _jammedUntil) return;

            _cooldown -= Time.deltaTime / (Time.time < _slowedUntil ? 1.5f : 1f);
            if (_cooldown > 0f) return;

            BloomEntity target = AcquireTarget();
            if (target != null)
            {
                _cooldown = fireInterval * (Time.time < _boostedUntil ? _boostIntervalMultiplier : 1f);
                FireAtTarget(target);
            }
        }

        private void FireAtTarget(BloomEntity target)
        {
            Vector3 dir = (target.transform.position - transform.position).normalized;
            GameObject projObj = PoolManager.Instance != null
                ? PoolManager.Instance.Spawn("Projectile", transform.position, Quaternion.identity)
                : null;

            if (projObj != null && projObj.TryGetComponent(out ProjectileEntity proj))
            {
                ProjectileStyle style = archetype switch
                {
                    TowerArchetype.Archer => ProjectileStyle.StraightPierce,
                    TowerArchetype.Boomerang => ProjectileStyle.CurvedBoomerang,
                    TowerArchetype.Cannon => ProjectileStyle.ExplosiveShell,
                    TowerArchetype.IceMage => ProjectileStyle.FrostNova,
                    _ => ProjectileStyle.StraightPierce
                };

                DamageType dmgType = archetype switch
                {
                    TowerArchetype.Cannon => DamageType.Explosion,
                    TowerArchetype.IceMage => DamageType.Frost,
                    TowerArchetype.Wizard => DamageType.Magic,
                    _ => DamageType.Sharp
                };

                Vector3 muzzle = transform.position + dir * .28f + Vector3.up * .12f;
                var renderer = GetComponent<SpriteRenderer>();
                if (TryGetComponent(out ActorMotion motion)) motion.AttackToward(target.transform.position);
                else if (renderer != null) renderer.flipX = dir.x < 0f;
                BattleArt.Active?.Attack(muzzle, target.transform.position, BattleArt.AttackColor(dmgType),
                    archetype == TowerArchetype.Cannon);
                BattleArt.Active?.Sound?.Play(BattleSound.CueFor(dmgType), muzzle.x);
                proj.Launch(style, muzzle, dir, 14f, damage, pierceCount, splashRadius, attackRange, dmgType);
                PopCount += damage;
            }
            else
            {
                // 투사체 프리팹 미연결 시에도 즉시 타격 동작 보장
                target.TakeDamage(damage, DamageType.Magic);
                PopCount += damage;
            }
        }

        public bool IsPathLocked(int pathIndex)
        {
            if (pathTiers[pathIndex] >= 5) return true;

            int activePaths = 0;
            bool anotherPathHasTier3OrAbove = false;

            for (int i = 0; i < 3; i++)
            {
                if (pathTiers[i] > 0) activePaths++;
                if (i != pathIndex && pathTiers[i] >= 3) anotherPathHasTier3OrAbove = true;
            }

            if (pathTiers[pathIndex] == 0 && activePaths >= 2) return true;
            if (anotherPathHasTier3OrAbove && pathTiers[pathIndex] == 2) return true;
            return false;
        }

        public bool TryUpgradePath(int pathIndex)
        {
            if (pathIndex < 0 || pathIndex > 2 || IsPathLocked(pathIndex)) return false;

            int cost = nextUpgradeCosts[pathIndex];
            if (!GameManager.Instance.TrySpendGold(cost)) return false;

            pathTiers[pathIndex]++;
            TotalInvestedGold += cost;

            if (pathIndex == 0) { damage += 1; pierceCount += 1; }
            else if (pathIndex == 1) { fireInterval *= 0.82f; }
            else if (pathIndex == 2) { attackRange += 0.55f; splashRadius += 0.3f; canDetectCamo = true; }

            nextUpgradeCosts[pathIndex] = Mathf.RoundToInt(cost * 1.65f);
            UpdateArtwork();
            BattleArt.Active?.Profile?.TrackUpgrade();
            return true;
        }

        private void UpdateArtwork()
        {
            BattleArt art = BattleArt.Active;
            if (art == null || !TryGetComponent(out SpriteRenderer renderer)) return;
            int upgrades = pathTiers[0] + pathTiers[1] + pathTiers[2];
            if (upgrades < 2) return;
            string sprite = archetype switch
            {
                TowerArchetype.Archer => "ArcherElite",
                TowerArchetype.Cannon => "CannonElite",
                TowerArchetype.IceMage => "IceElite",
                TowerArchetype.Wizard => "WizardElite",
                _ => null
            };
            if (sprite == null) return;
            renderer.sprite = art.Sprite(sprite);
            renderer.color = upgrades >= 5 ? new Color(1f, .91f, .66f) : Color.white;
            art.Impact(transform.position, new Color(.92f, .70f, .31f), upgrades >= 5 ? .67f : .44f);
        }

        public int GetSellRefund() => Mathf.RoundToInt(TotalInvestedGold * 0.75f);

        public void SellTower()
        {
            GameManager.Instance.AddGold(GetSellRefund());
            Destroy(gameObject);
        }

        public void CycleTargetPriority(int direction)
        {
            int next = ((int)Priority + direction + 4) % 4;
            Priority = (TargetPriority)next;
        }

        private BloomEntity AcquireTarget()
        {
            BloomEntity best = null;
            float bestScore = (Priority == TargetPriority.Last || Priority == TargetPriority.Close)
                ? float.MaxValue : float.MinValue;

            foreach (var bloom in BloomEntity.ActiveBlooms)
            {
                if (bloom.isCamo && !canDetectCamo) continue;
                float dist = Vector3.Distance(transform.position, bloom.transform.position);
                if (dist > attackRange) continue;

                float score = Priority switch
                {
                    TargetPriority.First => bloom.DistanceTravelled,
                    TargetPriority.Last => bloom.DistanceTravelled,
                    TargetPriority.Strong => (int)bloom.currentType * 1000f + bloom.DistanceTravelled,
                    TargetPriority.Close => dist,
                    _ => bloom.DistanceTravelled
                };

                bool isBetter = (Priority == TargetPriority.Last || Priority == TargetPriority.Close)
                    ? score < bestScore : score > bestScore;

                if (isBetter) { bestScore = score; best = bloom; }
            }
            return best;
        }
    }
}
