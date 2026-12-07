using System;
using System.Collections;
using System.Collections.Generic;
using AstralGuardians.Core;
using UnityEngine;
using UnityEngine.Events;

namespace AstralGuardians.Gameplay
{
    [Serializable]
    public class WaveSpawnGroup
    {
        public BloomType bloomType = BloomType.Red;
        public int count = 10;
        public float spawnInterval = 0.45f;
        public float startDelay = 0f;
        public bool isCamo = false;
        public bool isRegrow = false;
        public BossType bossType = BossType.None;
        public int bossHp = 2500;
        public bool bossBreachFailsStage;
    }

    [Serializable]
    public class WaveDefinition
    {
        public int waveNumber = 1;
        public int clearBonusGold = 120;
        public List<WaveSpawnGroup> groups = new();
    }

    public class WaveSpawner : MonoBehaviour
    {
        [Header("풀링 프리팹 등록")]
        [SerializeField] private GameObject bloomPrefab;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private GameObject popEffectPrefab;

        [Header("웨이브 편성 테이블")]
        [SerializeField] private List<WaveDefinition> waves = new();
        [SerializeField] private bool autoStartNextWave = false;

        [Header("노코드 UI 연동 이벤트")]
        public UnityEvent onWaveStarted;
        public UnityEvent onWaveCompleted;
        public UnityEvent<BossType> onBossSpawned;

        public bool IsSpawning { get; private set; }
        public int CompletedWaves => _currentWaveIndex;
        internal BossType WarningBoss { get; private set; }
        internal float WarningRemaining { get; private set; }
        internal const float BossWarningDuration = 2.4f;

        private readonly List<(WaveSpawnGroup group, float distance)> _pendingMinions = new();
        private bool _finiteStage;
        private int _minimumCore;

        internal void ConfigureStage(List<WaveDefinition> stageWaves, int minimumCore)
        {
            waves = stageWaves;
            _finiteStage = true;
            _minimumCore = minimumCore;
        }

        private int _currentWaveIndex;

        private void Start()
        {
            PoolManager.Instance.CreatePool("Bloom", bloomPrefab, 150);
            PoolManager.Instance.CreatePool("Projectile", projectilePrefab, 120);
            PoolManager.Instance.CreatePool("PopEffect", popEffectPrefab, 80);
        }

        internal void QueueMinions(BloomType type, int count, float distance, bool camo, bool regrow)
        {
            var group = new WaveSpawnGroup { bloomType = type, count = count, isCamo = camo, isRegrow = regrow };
            float farthestSpawn = Mathf.Max(0f, PathManager.Instance.TotalPathLength - 1f);
            _pendingMinions.Add((group, Mathf.Clamp(distance, 0f, farthestSpawn)));
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || GameManager.Instance.IsFinished) return;
            for (int i = _pendingMinions.Count - 1; i >= 0; i--)
            {
                var (group, distance) = _pendingMinions[i];
                if (!HasSpawnRoom(group, distance)) continue;

                SpawnSingleEnemy(group, distance);
                group.count--;
                if (group.count == 0) _pendingMinions.RemoveAt(i);
            }
        }

        private static bool HasSpawnRoom(WaveSpawnGroup group, float distance)
        {
            float radius = BloomEntity.SpacingFor(group.bloomType, group.bossType);
            foreach (var enemy in BloomEntity.ActiveBlooms)
                if (Mathf.Abs(enemy.DistanceTravelled - distance) < radius + enemy.SpacingRadius)
                    return false;
            return true;
        }

        public void StartNextWave()
        {
            if (IsSpawning || GameManager.Instance.IsFinished ||
                (_finiteStage && _currentWaveIndex >= waves.Count)) return;
            StartCoroutine(RunWaveRoutine(_currentWaveIndex));
        }

        private IEnumerator RunWaveRoutine(int index)
        {
            IsSpawning = true;
            int displayWave = index + 1;
            GameManager.Instance.AdvanceWave(displayWave);
            WaveDefinition def = index < waves.Count ? waves[index] : GenerateProceduralWave(displayWave);
            var bossGroup = def.groups.Find(group => group.bossType != BossType.None);
            bool showWarning = _finiteStage && bossGroup != null;
            if (showWarning)
            {
                WarningBoss = bossGroup.bossType;
                WarningRemaining = BossWarningDuration;
            }
            onWaveStarted?.Invoke();
            if (showWarning)
            {
                while (WarningRemaining > 0f)
                {
                    yield return null;
                    if (GameManager.Instance.IsFinished)
                    {
                        WarningBoss = BossType.None;
                        yield break;
                    }
                    if (!GameManager.Instance.IsPaused) WarningRemaining -= Time.unscaledDeltaTime;
                }
                WarningBoss = BossType.None;
            }

            foreach (var group in def.groups)
            {
                if (group.startDelay > 0f)
                    yield return new WaitForSeconds(group.startDelay);

                for (int i = 0; i < group.count; i++)
                {
                    while (GameManager.Instance.IsPaused || !HasSpawnRoom(group, 0f))
                    {
                        if (GameManager.Instance.IsFinished) yield break;
                        yield return null;
                    }
                    if (GameManager.Instance.IsFinished) yield break;

                    SpawnSingleEnemy(group, 0f);
                    yield return new WaitForSeconds(group.spawnInterval);
                }
            }

            while (BloomEntity.ActiveBlooms.Count > 0 || _pendingMinions.Count > 0)
                yield return new WaitForSeconds(0.25f);

            IsSpawning = false;
            _currentWaveIndex++;

            GameManager.Instance.AddGold(def.clearBonusGold);
            if (HeroController.ActiveHero != null)
                HeroController.ActiveHero.OnWaveCompletedBonus();

            if (_finiteStage && _currentWaveIndex == waves.Count)
            {
                var game = GameManager.Instance;
                if (game.CurrentLives >= _minimumCore) game.CompleteStage();
                else game.FailStage();
            }

            onWaveCompleted?.Invoke();

            if (autoStartNextWave)
                StartNextWave();
        }

        private void SpawnSingleEnemy(WaveSpawnGroup group, float distance)
        {
            Vector3 startPos = PathManager.Instance.GetPointAtDistance(distance);
            GameObject obj = PoolManager.Instance.Spawn("Bloom", startPos, Quaternion.identity);
            if (obj == null) return;

            obj.transform.localScale = Vector3.one;
            if (obj.TryGetComponent(out BloomEntity bloom))
            {
                bloom.Spawner = this;
                bloom.Initialize(group.bloomType, distance, group.isCamo, group.isRegrow);
            }

            var bossComp = obj.GetComponent<BossBloomBehaviour>();
            if (group.bossType != BossType.None)
            {
                if (bossComp == null) bossComp = obj.AddComponent<BossBloomBehaviour>();
                bossComp.SetupBoss(group.bossType, group.bossHp, group.bossBreachFailsStage);
                onBossSpawned?.Invoke(group.bossType);
            }
            else if (bossComp != null)
            {
                bossComp.bossType = BossType.None;
            }
        }

        private WaveDefinition GenerateProceduralWave(int waveNum)
        {
            var auto = new WaveDefinition
            {
                waveNumber = waveNum,
                clearBonusGold = 100 + waveNum * 5
            };

            auto.groups.Add(new WaveSpawnGroup
            {
                bloomType = waveNum >= 40 ? BloomType.Ceramic : BloomType.Pink,
                count = 15 + waveNum,
                spawnInterval = Mathf.Max(0.12f, 0.45f - waveNum * 0.004f),
                isCamo = (waveNum % 5 == 0)
            });

            if (waveNum % 20 == 0)
            {
                BossType boss = (waveNum % 60 == 0) ? BossType.Glacies :
                                (waveNum % 40 == 0) ? BossType.Vortex : BossType.Ironos;
                auto.groups.Add(new WaveSpawnGroup
                {
                    bloomType = BloomType.Moab,
                    count = 1,
                    bossType = boss,
                    bossHp = 2000 + waveNum * 120
                });
            }
            return auto;
        }
    }
}
