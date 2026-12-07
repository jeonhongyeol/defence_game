using System.Collections.Generic;
using AstralGuardians.Core;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public enum ProjectileStyle { StraightPierce, CurvedBoomerang, ExplosiveShell, FrostNova }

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

        private readonly HashSet<BloomEntity> _hitBlooms = new();
        private readonly List<BloomEntity> _buffer = new();

        public void Launch(ProjectileStyle style, Vector3 origin, Vector3 dir, float speed, int damage, int pierce, float splashRadius, float maxRange, DamageType dmgType)
        {
            _style = style;
            _origin = origin;
            _direction = dir.normalized;
            _speed = speed;
            _damage = damage;
            _remainingPierce = pierce;
            _splashRadius = splashRadius;
            _maxRange = maxRange;
            _damageType = dmgType;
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
                    _ => "ArrowShot"
                };
                renderer.sprite = BattleArt.Active.Sprite(artwork);
                renderer.color = Color.white;
                float width = style == ProjectileStyle.ExplosiveShell ? .70f : .76f;
                renderer.transform.localScale = Vector3.one * (width / renderer.sprite.bounds.size.x);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            }

            if (_style == ProjectileStyle.FrostNova)
            {
                BattleArt.Active?.FrostNova(origin, maxRange);
                TriggerAreaEffect(origin, maxRange, true);
                PoolManager.Instance.Despawn("Projectile", gameObject);
            }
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
                transform.position += _direction * (_speed * Time.deltaTime);
                if (Vector3.Distance(_origin, transform.position) > _maxRange + 1.5f)
                {
                    PoolManager.Instance.Despawn("Projectile", gameObject);
                    return;
                }
            }

            BattleArt art = BattleArt.Active;
            if (art != null && art.Profile?.LowEffects != true && _elapsed >= _nextGlint)
            {
                art.ProjectileGlint(previousPosition, _damageType);
                _nextGlint = _elapsed + .035f;
            }
            CheckCollisions(previousPosition);
        }

        private void CheckCollisions(Vector3 previousPosition)
        {
            _buffer.Clear();
            _buffer.AddRange(BloomEntity.ActiveBlooms);

            Vector3 step = transform.position - previousPosition;
            float stepSquared = step.sqrMagnitude;
            foreach (var bloom in _buffer)
            {
                if (bloom == null || !bloom.gameObject.activeInHierarchy) continue;
                if (_hitBlooms.Contains(bloom)) continue;

                Vector3 offset = bloom.transform.position - previousPosition;
                float fraction = stepSquared > 0f ? Mathf.Clamp01(Vector3.Dot(offset, step) / stepSquared) : 0f;
                Vector3 hitPosition = previousPosition + step * fraction;
                if ((bloom.transform.position - hitPosition).sqrMagnitude <= bloom.HitRadius * bloom.HitRadius)
                {
                    _hitBlooms.Add(bloom);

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
                if (bloom != null && bloom.gameObject.activeInHierarchy &&
                    Vector3.Distance(center, bloom.transform.position) <= radius)
                {
                    if (applySlow) bloom.ApplySlow(0.45f, 1.8f + .25f * (BattleArt.Active?.Profile?.ResearchRank(2) ?? 0));
                    bloom.TakeDamage(_damage, _damageType);
                }
            }
        }
    }
}
