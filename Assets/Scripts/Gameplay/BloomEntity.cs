using System.Collections.Generic;
using AstralGuardians.Core;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public enum DamageType { Sharp, Explosion, Fire, Magic, Frost }
    public enum BloomType { Red = 1, Blue = 2, Green = 3, Yellow = 4, Pink = 5, Lead = 6, Ceramic = 7, Moab = 8 }

    public class BloomEntity : MonoBehaviour
    {
        public static readonly List<BloomEntity> ActiveBlooms = new();

        public BloomType currentType;
        public int currentHp;
        public float moveSpeed;
        public bool isCamo;
        public bool isRegrow;
        public float DistanceTravelled { get; private set; }

        private SpriteRenderer _sr;
        private float _slowMultiplier = 1f;
        private float _slowTimer = 0f;

        private void Awake() => _sr = GetComponent<SpriteRenderer>();
        private void OnEnable() => ActiveBlooms.Add(this);
        private void OnDisable() => ActiveBlooms.Remove(this);

        public void Initialize(BloomType type, float startDist, bool camo = false, bool regrow = false)
        {
            currentType = type;
            DistanceTravelled = startDist;
            isCamo = camo;
            isRegrow = regrow;
            _slowMultiplier = 1f;
            _slowTimer = 0f;
            ApplyStats(type);
        }

        private void Update()
        {
            if (PathManager.Instance == null) return;

            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f) _slowMultiplier = 1f;
            }

            DistanceTravelled += moveSpeed * _slowMultiplier * Time.deltaTime;
            if (PathManager.Instance.IsReachedEnd(DistanceTravelled))
            {
                var game = GameManager.Instance;
                bool bossBreach = TryGetComponent(out BossBloomBehaviour boss) && boss.BreachFailsStage;
                game.TakeCoreDamage(bossBreach ? game.CurrentLives : (int)currentType);
                PoolManager.Instance.Despawn("Bloom", gameObject);
                return;
            }
            transform.position = PathManager.Instance.GetPointAtDistance(DistanceTravelled);
        }

        public void ApplySlow(float speedMultiplier, float duration)
        {
            _slowMultiplier = Mathf.Min(_slowMultiplier, speedMultiplier);
            _slowTimer = Mathf.Max(_slowTimer, duration);
        }

        public void TakeDamage(int dmg, DamageType dmgType)
        {
            if (currentType == BloomType.Lead && (dmgType == DamageType.Sharp || dmgType == DamageType.Frost))
                return;

            currentHp -= dmg;
            GameManager.Instance.AddGold(1);

            if (currentHp <= 0)
            {
                PoolManager.Instance.Spawn("PopEffect", transform.position, Quaternion.identity);
                if (currentType == BloomType.Red)
                {
                    PoolManager.Instance.Despawn("Bloom", gameObject);
                    return;
                }
                if (currentType == BloomType.Ceramic)
                {
                    SpawnChild(BloomType.Pink, DistanceTravelled - 0.15f);
                    Initialize(BloomType.Pink, DistanceTravelled + 0.15f, isCamo, isRegrow);
                    return;
                }
                if (currentType == BloomType.Moab)
                {
                    for (int i = 0; i < 4; i++)
                        SpawnChild(BloomType.Ceramic, DistanceTravelled - (i * 0.2f));
                    PoolManager.Instance.Despawn("Bloom", gameObject);
                    return;
                }
                Initialize((BloomType)((int)currentType - 1), DistanceTravelled, isCamo, isRegrow);
            }
        }

        private void SpawnChild(BloomType type, float dist)
        {
            var go = PoolManager.Instance.Spawn("Bloom", transform.position, Quaternion.identity);
            if (go != null && go.TryGetComponent(out BloomEntity b))
                b.Initialize(type, dist, isCamo, isRegrow);
        }

        private void ApplyStats(BloomType type)
        {
            if (_sr == null) return;
            switch (type)
            {
                case BloomType.Red:     currentHp = 1;   moveSpeed = 2.5f; _sr.color = Color.red; break;
                case BloomType.Blue:    currentHp = 1;   moveSpeed = 3.2f; _sr.color = Color.blue; break;
                case BloomType.Green:   currentHp = 1;   moveSpeed = 4.0f; _sr.color = Color.green; break;
                case BloomType.Yellow:  currentHp = 1;   moveSpeed = 5.2f; _sr.color = Color.yellow; break;
                case BloomType.Pink:    currentHp = 1;   moveSpeed = 6.5f; _sr.color = new Color(1f, 0.4f, 0.7f); break;
                case BloomType.Lead:    currentHp = 1;   moveSpeed = 2.2f; _sr.color = Color.gray; break;
                case BloomType.Ceramic: currentHp = 10;  moveSpeed = 4.5f; _sr.color = new Color(0.75f, 0.45f, 0.2f); break;
                case BloomType.Moab:    currentHp = 200; moveSpeed = 1.4f; _sr.color = new Color(0.2f, 0.6f, 1f); break;
            }
        }
    }
}
