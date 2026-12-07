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
        private Vector3 _originalScale;

        internal bool BreachFailsStage { get; private set; }

        private void Awake() => _bloom = GetComponent<BloomEntity>();

        public void SetupBoss(BossType type, int hp, bool breachFailsStage = false)
        {
            bossType = type;
            BreachFailsStage = breachFailsStage;
            _originalScale = transform.localScale;
            maxBossHp = hp;
            _bloom.currentHp = hp;
            _lastSkullThreshold = 4;
            _skillTimer = skillInterval;

            transform.localScale = _originalScale * 1.85f;
            _bloom.moveSpeed = type == BossType.Vortex ? 1.35f : 0.9f;
            _bloom.RefreshArtwork(true);
            BattleArt.Active?.Impact(transform.position, new Color(.97f, .49f, .16f), .75f);
        }

        private void OnDisable()
        {
            if (_originalScale != Vector3.zero) transform.localScale = _originalScale;
            _originalScale = Vector3.zero;
            bossType = BossType.None;
            BreachFailsStage = false;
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
                    _bloom.currentHp = Mathf.Min(maxBossHp, _bloom.currentHp + Mathf.Min(150, Mathf.Max(1, maxBossHp / 10)));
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
                    FreezeNearbyTowers(2, 2.5f);
            }
        }

        private IEnumerator VortexStormRoutine()
        {
            float origSpeed = _bloom.moveSpeed;
            _bloom.moveSpeed = origSpeed * 2.0f;

            foreach (var tower in TowerController.ActiveTowers)
            {
                if (Vector3.Distance(transform.position, tower.transform.position) <= auraRadius)
                    tower.SlowAttacks(4f);
            }

            yield return new WaitForSeconds(4.0f);

            _bloom.moveSpeed = origSpeed;
        }

        private void FreezeNearbyTowers(int count, float duration)
        {
            foreach (var tower in TowerController.ActiveTowers)
            {
                if (Vector3.Distance(transform.position, tower.transform.position) > auraRadius * 1.4f)
                    continue;

                tower.Jam(duration);
                if (--count == 0) break;
            }
        }
    }
}
