using System.Collections;
using AstralGuardians.Core;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public enum BossType { None, Ironos, Vortex, Glacies, Ignis, Scout }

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

        internal static string DisplayName(BossType type) => type switch
        {
            BossType.Ironos => "아이어노스",
            BossType.Scout => "정찰 비행선",
            BossType.Vortex => "볼텍스",
            BossType.Glacies => "글라키에스",
            BossType.Ignis => "화염룡 이그니스",
            _ => ""
        };

        internal static string Artwork(BossType type) => type switch
        {
            BossType.Ironos or BossType.Scout => "Airship",
            BossType.Vortex => "StormShip",
            BossType.Glacies => "GlacierShip",
            BossType.Ignis => "Ignis",
            _ => null
        };

        private void Awake() => _bloom = GetComponent<BloomEntity>();

        public void SetupBoss(BossType type, int hp, bool breachFailsStage = false)
        {
            bossType = type;
            BreachFailsStage = breachFailsStage;
            _originalScale = transform.localScale;
            maxBossHp = hp;
            _bloom.currentHp = hp;
            _lastSkullThreshold = 4;
            _skillTimer = type == BossType.Ignis ? 3.4f : skillInterval;

            transform.localScale = _originalScale * (type == BossType.Scout ? 1.55f : 1.85f);
            _bloom.moveSpeed = type == BossType.Vortex ? 1.35f : type == BossType.Ignis ? 1.05f : .9f;
            _bloom.RefreshArtwork(true);
            BattleArt.Active?.Profile?.DiscoverEnemy(type == BossType.Scout ? "ScoutAirship" : Artwork(type));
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
                _skillTimer = bossType == BossType.Ignis ? 5f : skillInterval;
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
                case BossType.Ignis:
                    ScorchNearbyTowers();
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

        private void ScorchNearbyTowers()
        {
            Color flame = BattleArt.AttackColor(DamageType.Fire);
            BattleArt.Active?.Sound?.Play(SoundCue.Cannon, transform.position.x);
            BattleArt.Active?.Impact(transform.position, flame, 1.2f);
            foreach (var tower in TowerController.ActiveTowers)
            {
                if ((tower.transform.position - transform.position).sqrMagnitude > auraRadius * auraRadius)
                    continue;
                tower.SlowAttacks(3f);
                BattleArt.Active?.Attack(tower.transform.position, transform.position, flame, false);
            }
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
