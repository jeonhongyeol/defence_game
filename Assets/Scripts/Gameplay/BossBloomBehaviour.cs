using System.Collections;
using AstralGuardians.Core;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public enum BossType { None, Ironos, Vortex, Glacies }

    [RequireComponent(typeof(BloomEntity))]
    public class BossBloomBehaviour : MonoBehaviour
    {
        public BossType bossType = BossType.Ironos;
        public int maxBossHp = 2500;
        public float skillInterval = 8f;
        public float auraRadius = 4.5f;

        private BloomEntity _bloom;
        private float _skillTimer;
        private int _lastSkullThreshold = 4;

        private void Awake() => _bloom = GetComponent<BloomEntity>();

        public void SetupBoss(BossType type, int hp)
        {
            bossType = type;
            maxBossHp = hp;
            _bloom.currentHp = hp;
            _lastSkullThreshold = 4;
            _skillTimer = skillInterval;

            transform.localScale = Vector3.one * 1.85f;
            _bloom.moveSpeed = type == BossType.Vortex ? 1.35f : 0.9f;
        }

        private void Update()
        {
            if (bossType == BossType.None || !_bloom.gameObject.activeInHierarchy) return;

            _skillTimer -= Time.deltaTime;
            if (_skillTimer <= 0f)
            {
                _skillTimer = skillInterval;
                TriggerPeriodicSkill();
            }

            CheckSkullPhaseThreshold();
        }

        private void TriggerPeriodicSkill()
        {
            switch (bossType)
            {
                case BossType.Ironos:
                    _bloom.currentHp = Mathf.Min(maxBossHp, _bloom.currentHp + 150);
                    break;
                case BossType.Vortex:
                    StartCoroutine(VortexStormRoutine());
                    break;
                case BossType.Glacies:
                    for (int i = 0; i < 3; i++)
                    {
                        var minion = PoolManager.Instance.Spawn("Bloom", transform.position, Quaternion.identity);
                        if (minion != null && minion.TryGetComponent(out BloomEntity b))
                            b.Initialize(BloomType.Ceramic, Mathf.Max(0f, _bloom.DistanceTravelled - (i * 0.25f)));
                    }
                    break;
            }
        }

        private void CheckSkullPhaseThreshold()
        {
            float hpRatio = (float)_bloom.currentHp / maxBossHp;
            int currentQuarter = Mathf.CeilToInt(hpRatio * 4f);

            if (currentQuarter < _lastSkullThreshold && currentQuarter > 0)
            {
                _lastSkullThreshold = currentQuarter;
                if (bossType == BossType.Glacies)
                    StartCoroutine(FreezeNearbyTowersRoutine(2, 5f));
            }
        }

        private IEnumerator VortexStormRoutine()
        {
            float origSpeed = _bloom.moveSpeed;
            _bloom.moveSpeed = origSpeed * 2.0f;

            foreach (var tower in TowerController.ActiveTowers)
            {
                if (Vector3.Distance(transform.position, tower.transform.position) <= auraRadius)
                    tower.fireInterval *= 1.5f;
            }

            yield return new WaitForSeconds(4.0f);

            _bloom.moveSpeed = origSpeed;
            foreach (var tower in TowerController.ActiveTowers)
                tower.fireInterval = Mathf.Max(0.15f, tower.fireInterval / 1.5f);
        }

        private IEnumerator FreezeNearbyTowersRoutine(int count, float duration)
        {
            int frozen = 0;
            foreach (var tower in TowerController.ActiveTowers)
            {
                if (frozen >= count) break;
                if (Vector3.Distance(transform.position, tower.transform.position) <= auraRadius * 1.4f)
                {
                    tower.enabled = false;
                    frozen++;
                    StartCoroutine(UnfreezeTowerAfterDelay(tower, duration));
                }
            }
            yield return null;
        }

        private static IEnumerator UnfreezeTowerAfterDelay(TowerController tower, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (tower != null) tower.enabled = true;
        }
    }
}
