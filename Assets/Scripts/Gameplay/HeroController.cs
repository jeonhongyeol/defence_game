using System.Collections.Generic;
using AstralGuardians.Core;
using UnityEngine;
using UnityEngine.Events;

namespace AstralGuardians.Gameplay
{
    public enum HeroId { Leona, Silvia, Volt, Arcana }

    public class HeroController : MonoBehaviour
    {
        public static HeroController ActiveHero { get; private set; }

        [Header("영웅 기본 설정")]
        public HeroId heroId = HeroId.Leona;
        public string heroNameKey = "HERO_LEONA_NAME";
        public float attackRange = 4.2f;
        public float baseAttackInterval = 0.75f;
        public int baseDamage = 2;

        [Header("레벨 및 성장 (전투 중 자동 레벨업)")]
        public int currentLevel = 1;
        public int maxLevel = 20;
        public float currentXp = 0f;
        public float xpToNextLevel = 100f;

        [Header("액티브 스킬 쿨타임 (초)")]
        public float skill1Cooldown = 18f;
        public float skill2Cooldown = 35f;
        public int skill2UnlockLevel = 7;
        public float Skill1Remaining { get; private set; }
        public float Skill2Remaining { get; private set; }

        [Header("노코드 UI 연동 이벤트")]
        public UnityEvent<int> onHeroLevelUp;
        public UnityEvent<float> onSkill1CooldownRatio;
        public UnityEvent<float> onSkill2CooldownRatio;

        private float _attackTimer;
        private float _swordHitAt;
        private BloomEntity _swordTarget;
        private int _swordTargetVersion;
        private int AttackDamage => baseDamage + currentLevel / 3;
        private readonly List<BloomEntity> _frozenBuffer = new();

        private void OnEnable() => ActiveHero = this;
        private void OnDisable()
        {
            _swordTarget = null;
            if (ActiveHero == this) ActiveHero = null;
        }

        private void Start()
        {
            if (heroId == HeroId.Silvia) attackRange = 7.5f;
            onHeroLevelUp?.Invoke(currentLevel);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            UpdateCooldowns();
            ApplyPassiveAura();
            HandleAutoAttack();
        }

        private void UpdateCooldowns()
        {
            if (Skill1Remaining > 0f)
            {
                Skill1Remaining = Mathf.Max(0f, Skill1Remaining - Time.deltaTime);
                onSkill1CooldownRatio?.Invoke(Skill1Remaining / skill1Cooldown);
            }
            if (Skill2Remaining > 0f)
            {
                Skill2Remaining = Mathf.Max(0f, Skill2Remaining - Time.deltaTime);
                onSkill2CooldownRatio?.Invoke(Skill2Remaining / skill2Cooldown);
            }
        }

        private void ApplyPassiveAura()
        {
            if (heroId == HeroId.Arcana)
            {
                foreach (var bloom in BloomEntity.ActiveBlooms)
                {
                    if (Vector3.Distance(transform.position, bloom.transform.position) <= attackRange)
                        bloom.ApplySlow(0.75f, 0.2f);
                }
            }
        }

        private void HandleAutoAttack()
        {
            _attackTimer -= Time.deltaTime;
            bool canSeeCamo = heroId == HeroId.Silvia || heroId == HeroId.Arcana || currentLevel >= 5;
            if (_swordTarget != null)
            {
                if (Time.time < _swordHitAt) return;

                BloomEntity pending = _swordTarget;
                _swordTarget = null;
                if (pending.SpawnVersion != _swordTargetVersion || !pending.CanBeTargeted(DamageType.Fire, canSeeCamo))
                    pending = FindTarget(DamageType.Fire, canSeeCamo);
                if (pending != null) ReleaseSword(pending);
                else _attackTimer = 0f;
            }

            if (_attackTimer > 0f) return;

            DamageType dmgType = heroId switch
            {
                HeroId.Leona => DamageType.Fire,
                HeroId.Silvia => DamageType.Sharp,
                HeroId.Volt => DamageType.Explosion,
                _ => DamageType.Magic
            };
            BloomEntity target = FindTarget(dmgType, canSeeCamo);
            if (target == null) return;

            _attackTimer = baseAttackInterval;
            if (TryGetComponent(out ActorMotion motion))
                motion.AttackToward(target.transform.position, heroId == HeroId.Leona);
            else if (TryGetComponent(out SpriteRenderer renderer))
                renderer.flipX = target.transform.position.x < transform.position.x;

            if (heroId == HeroId.Leona)
            {
                _swordTarget = target;
                _swordTargetVersion = target.SpawnVersion;
                _swordHitAt = Time.time + ActorMotion.SwordWindup;
                return;
            }

            BattleArt.Active?.Attack(transform.position, target.transform.position,
                BattleArt.AttackColor(dmgType), false);
            BattleArt.Active?.Sound?.Play(BattleSound.CueFor(dmgType), transform.position.x);
            HitTarget(target, dmgType);
        }

        private void ReleaseSword(BloomEntity target)
        {
            Vector3 targetPosition = target.transform.position;
            if (TryGetComponent(out ActorMotion motion)) motion.FaceToward(targetPosition);
            Vector3 direction = (targetPosition - transform.position).normalized;
            Vector3 origin = Vector3.MoveTowards(transform.position, targetPosition, .45f);
            BattleArt.Active?.FlamingSwordRelease(origin, direction);
            BattleArt.Active?.Sound?.Play(SoundCue.Sword, origin.x);

            PoolManager pool = PoolManager.Instance;
            GameObject shot = pool != null ? pool.Spawn("Projectile", origin, Quaternion.identity) : null;
            if (shot != null && shot.TryGetComponent(out ProjectileEntity projectile))
            {
                projectile.LaunchSword(origin, target, AttackDamage, attackRange, this);
                return;
            }

            if (shot != null) pool.Despawn("Projectile", shot);
            BattleArt.Active?.FlamingSwordImpact(targetPosition);
            HitTarget(target, DamageType.Fire);
        }

        private void HitTarget(BloomEntity target, DamageType type)
        {
            int damage = AttackDamage;
            target.TakeDamage(damage, type);
            GainExperience(damage * 2.5f);
        }

        public void GainExperience(float amount)
        {
            if (currentLevel >= maxLevel) return;
            currentXp += amount;
            while (currentXp >= xpToNextLevel && currentLevel < maxLevel)
            {
                currentXp -= xpToNextLevel;
                currentLevel++;
                xpToNextLevel *= 1.25f;
                onHeroLevelUp?.Invoke(currentLevel);
            }
        }

        public void ActivateSkill1()
        {
            if (Skill1Remaining > 0f) return;
            Skill1Remaining = skill1Cooldown;
            BattleArt.Active?.Sound?.Play(SoundCue.Magic, transform.position.x);

            switch (heroId)
            {
                case HeroId.Leona:
                    BattleArt.Active?.Impact(transform.position, BattleArt.AttackColor(DamageType.Fire), attackRange * 1.15f);
                    DamageBloomsInRadius(transform.position, attackRange * 1.4f, 6 + currentLevel, DamageType.Fire);
                    break;
                case HeroId.Silvia:
                    var strongest = FindStrongestBloom();
                    if (strongest != null) strongest.TakeDamage(25 + currentLevel * 4, DamageType.Sharp);
                    break;
                case HeroId.Volt:
                    foreach (var b in BloomEntity.ActiveBlooms)
                        if (Vector3.Distance(transform.position, b.transform.position) <= attackRange * 1.3f)
                            b.ApplySlow(0f, 2.5f);
                    DamageBloomsInRadius(transform.position, attackRange * 1.3f, 4 + currentLevel, DamageType.Explosion);
                    break;
                case HeroId.Arcana:
                    DamageBloomsInRadius(transform.position, attackRange * 1.5f, 3, DamageType.Magic);
                    break;
            }
        }

        public void ActivateSkill2()
        {
            if (Skill2Remaining > 0f || currentLevel < skill2UnlockLevel) return;
            Skill2Remaining = skill2Cooldown;
            BattleArt.Active?.Sound?.Play(SoundCue.Magic, transform.position.x);

            switch (heroId)
            {
                case HeroId.Leona:
                    foreach (var tower in TowerController.ActiveTowers)
                        tower.BoostAttacks(.65f, 8f);
                    BattleArt.Active?.Impact(transform.position, new Color(.35f, .83f, 1f), attackRange * .9f);
                    break;
                case HeroId.Silvia:
                    DamageBloomsInRadius(Vector3.zero, 999f, 8 + currentLevel, DamageType.Sharp);
                    break;
                case HeroId.Volt:
                    GameManager.Instance.AddGold(250 + currentLevel * 35);
                    break;
                case HeroId.Arcana:
                    foreach (var b in BloomEntity.ActiveBlooms)
                        b.ApplySlow(0f, 4.0f);
                    break;
            }
        }

        public void OnWaveCompletedBonus()
        {
            if (heroId == HeroId.Volt)
                GameManager.Instance.AddGold(60 + currentLevel * 10);
        }

        private void DamageBloomsInRadius(Vector3 center, float radius, int dmg, DamageType type)
        {
            _frozenBuffer.Clear();
            _frozenBuffer.AddRange(BloomEntity.ActiveBlooms);
            foreach (var bloom in _frozenBuffer)
            {
                if (bloom != null && bloom.gameObject.activeInHierarchy &&
                    Vector3.Distance(center, bloom.transform.position) <= radius)
                {
                    bloom.TakeDamage(dmg, type);
                }
            }
        }

        private BloomEntity FindTarget(DamageType type, bool canSeeCamo)
        {
            BloomEntity best = null;
            float maxDist = -1f;
            foreach (var b in BloomEntity.ActiveBlooms)
            {
                if (!b.CanBeTargeted(type, canSeeCamo)) continue;
                if (b.DistanceToEdge(transform.position) <= attackRange && b.DistanceTravelled > maxDist)
                {
                    maxDist = b.DistanceTravelled;
                    best = b;
                }
            }
            return best;
        }

        private BloomEntity FindStrongestBloom()
        {
            BloomEntity best = null;
            int highestRank = -1;
            foreach (var b in BloomEntity.ActiveBlooms)
            {
                if ((int)b.currentType > highestRank)
                {
                    highestRank = (int)b.currentType;
                    best = b;
                }
            }
            return best;
        }
    }
}
