using System.Collections.Generic;
using AstralGuardians.Core;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public enum ProjectileStyle { StraightPierce, CurvedBoomerang, ExplosiveShell, FrostNova, FierySword }

    public class ProjectileEntity : MonoBehaviour
    {
        private ProjectileStyle _style;
        private Vector3 _origin;
        private Vector3 _direction;
        private float _speed;
        private int _damage;
        private int _remainingPierce;
        private float _splashRadius;
        private float _maxRange;
        private DamageType _damageType;
        private float _elapsed;
        private float _nextGlint;
        private float _distanceTravelled;
        private BloomEntity _target;
        private int _targetVersion;
        private bool _canSeeCamo;
        private HeroController _swordOwner;

        private readonly HashSet<BloomEntity> _hitBlooms = new();
        private readonly List<BloomEntity> _buffer = new();

        public void Launch(ProjectileStyle style, Vector3 origin, Vector3 dir, float speed, int damage, int pierce,
            float splashRadius, float maxRange, DamageType dmgType, BloomEntity target = null, bool canSeeCamo = true)
        {
            _style = style;
            _origin = origin;
            _direction = dir.sqrMagnitude > .0001f ? dir.normalized : Vector3.right;
            _speed = speed;
            _damage = damage;
            _remainingPierce = pierce;
            _splashRadius = splashRadius;
            _maxRange = maxRange;
            _damageType = dmgType;
            _distanceTravelled = 0f;
            _target = target;
            _targetVersion = target != null ? target.SpawnVersion : 0;
            _canSeeCamo = canSeeCamo;
            _swordOwner = null;
            _elapsed = 0f;
            _nextGlint = 0f;
            _hitBlooms.Clear();
            transform.position = origin;
            if (BattleArt.Active != null && TryGetComponent(out SpriteRenderer renderer))
            {
                string artwork = dmgType switch
                {
                    DamageType.Explosion => "ShellShot",
                    DamageType.Magic => "ArcaneShot",
                    DamageType.Frost => "FrostShot",
                    DamageType.Fire => "ForgeSword",
                    _ => "ArrowShot"
                };
                renderer.sprite = BattleArt.Active.Sprite(artwork);
                renderer.color = Color.white;
                float width = style == ProjectileStyle.FierySword ? .93f : style == ProjectileStyle.ExplosiveShell ? .70f : .76f;
                renderer.transform.localScale = Vector3.one * (width / renderer.sprite.bounds.size.x);
                FaceDirection(_direction);
            }

            if (_style == ProjectileStyle.FrostNova)
            {
                BattleArt.Active?.FrostNova(origin, maxRange);
                TriggerAreaEffect(origin, maxRange, true);
                PoolManager.Instance.Despawn("Projectile", gameObject);
            }
        }

        internal void LaunchSword(Vector3 origin, BloomEntity target, int damage, float maxRange, HeroController owner)
        {
            Launch(ProjectileStyle.FierySword, origin, target.transform.position - origin, 15f, damage, 1, 0f,
                maxRange, DamageType.Fire, target);
            _swordOwner = owner;
        }

        private void FaceDirection(Vector3 direction)
        {
            if (direction.sqrMagnitude <= .0001f) return;
            // The sword texture points up and right before rotation.
            float artworkAngle = _style == ProjectileStyle.FierySword ? 46f : 0f;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - artworkAngle);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            Vector3 previousPosition = transform.position;
            _elapsed += Time.deltaTime;

            if (_style == ProjectileStyle.CurvedBoomerang)
            {
                float angle = _elapsed * 320f * Mathf.Deg2Rad;
                float radius = Mathf.Sin(Mathf.Min(Mathf.PI, _elapsed * 3.2f)) * _maxRange;
                Vector3 perp = new Vector3(-_direction.y, _direction.x, 0f);
                transform.position = _origin + (_direction * radius) + (perp * Mathf.Sin(angle) * 1.1f);
                transform.Rotate(0f, 0f, 720f * Time.deltaTime);

                if (_elapsed >= 1.0f)
                {
                    PoolManager.Instance.Despawn("Projectile", gameObject);
                    return;
                }
            }
            else
            {
                bool tracking = _target != null && _target.SpawnVersion == _targetVersion &&
                    _target.CanBeTargeted(_damageType, _canSeeCamo);
                if (_style == ProjectileStyle.FierySword && !tracking)
                {
                    PoolManager.Instance.Despawn("Projectile", gameObject);
                    return;
                }

                float distance = Mathf.Min(_speed * Time.deltaTime, Mathf.Max(0f, _maxRange + 1.5f - _distanceTravelled));
                if (tracking)
                {
                    Vector3 toTarget = _target.transform.position - previousPosition;
                    FaceDirection(toTarget);
                    if (toTarget.sqrMagnitude > .0001f) _direction = toTarget.normalized;
                    transform.position = Vector3.MoveTowards(previousPosition, _target.transform.position, distance);
                }
                else
                    transform.position += _direction * distance;
                _distanceTravelled += Vector3.Distance(previousPosition, transform.position);
            }

            BattleArt art = BattleArt.Active;
            if (art != null && art.Profile?.LowEffects != true && _elapsed >= _nextGlint)
            {
                art.ProjectileGlint(previousPosition, _damageType);
                _nextGlint = _elapsed + .035f;
            }
            if (_style == ProjectileStyle.FierySword)
            {
                Vector3 hit = _target.transform.position;
                if ((transform.position - hit).sqrMagnitude <= .23f * .23f)
                {
                    art?.FlamingSwordImpact(hit);
                    _target.TakeDamage(_damage, DamageType.Fire);
                    if (_swordOwner != null) _swordOwner.GainExperience(_damage * 2.5f);
                    PoolManager.Instance.Despawn("Projectile", gameObject);
                    return;
                }
            }
            else
                CheckCollisions(previousPosition);

            if (gameObject.activeSelf && _style != ProjectileStyle.CurvedBoomerang &&
                _distanceTravelled >= _maxRange + 1.499f)
                PoolManager.Instance.Despawn("Projectile", gameObject);
        }

        private void CheckCollisions(Vector3 previousPosition)
        {
            _buffer.Clear();
            _buffer.AddRange(BloomEntity.ActiveBlooms);

            Vector3 step = transform.position - previousPosition;
            float stepSquared = step.sqrMagnitude;
            foreach (var bloom in _buffer)
            {
                if (bloom == null || !bloom.CanBeTargeted(_damageType, _canSeeCamo)) continue;
                if (_hitBlooms.Contains(bloom)) continue;

                Vector3 offset = bloom.transform.position - previousPosition;
                float fraction = stepSquared > 0f ? Mathf.Clamp01(Vector3.Dot(offset, step) / stepSquared) : 0f;
                Vector3 hitPosition = previousPosition + step * fraction;
                if ((bloom.transform.position - hitPosition).sqrMagnitude <= bloom.HitRadius * bloom.HitRadius)
                {
                    _hitBlooms.Add(bloom);
                    if (bloom == _target) _target = null;

                    if (_style == ProjectileStyle.ExplosiveShell)
                    {
                        BattleArt.Active?.Impact(hitPosition, BattleArt.AttackColor(DamageType.Explosion), _splashRadius);
                        BattleArt.Active?.Sound?.Play(SoundCue.Impact, hitPosition.x);
                        TriggerAreaEffect(hitPosition, _splashRadius, false);
                        PoolManager.Instance.Despawn("Projectile", gameObject);
                        return;
                    }

                    bloom.TakeDamage(_damage, _damageType);
                    _remainingPierce--;
                    if (_remainingPierce <= 0)
                    {
                        PoolManager.Instance.Despawn("Projectile", gameObject);
                        return;
                    }
                }
            }
        }

        private void TriggerAreaEffect(Vector3 center, float radius, bool applySlow)
        {
            _buffer.Clear();
            _buffer.AddRange(BloomEntity.ActiveBlooms);
            foreach (var bloom in _buffer)
            {
                if (bloom != null && bloom.isActiveAndEnabled && bloom.CanTakeDamage(_damageType) &&
                    (applySlow ? bloom.DistanceToEdge(center) : Vector3.Distance(center, bloom.transform.position)) <= radius)
                {
                    if (applySlow) bloom.ApplySlow(0.45f, 1.8f + .25f * (BattleArt.Active?.Profile?.ResearchRank(2) ?? 0));
                    bloom.TakeDamage(_damage, _damageType);
                }
            }
        }
    }
}
