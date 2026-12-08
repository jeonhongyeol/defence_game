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
        public int MaxHealth { get; internal set; }
        public float moveSpeed;
        public bool isCamo;
        public bool isRegrow;
        public float DistanceTravelled { get; private set; }

        private SpriteRenderer _sr;
        internal WaveSpawner Spawner { private get; set; }
        internal float SpacingRadius { get; set; } = .50f;
        internal float HitRadius { get; private set; } = .45f;
        private float _slowMultiplier = 1f;
        private float _slowTimer = 0f;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (BattleArt.Active != null && _sr != null)
                BattleArt.Active.Shadow(transform.position + Vector3.down * .2f, .58f, transform);
        }
        internal int SpawnVersion { get; private set; }

        private void OnEnable()
        {
            SpawnVersion++;
            ActiveBlooms.Add(this);
        }
        private void OnDisable() => ActiveBlooms.Remove(this);

        public void Initialize(BloomType type, float startDist, bool camo = false, bool regrow = false)
        {
            currentType = type;
            DistanceTravelled = Mathf.Max(0f, startDist);
            SpacingRadius = SpacingFor(type);
            isCamo = camo;
            isRegrow = regrow;
            _slowMultiplier = 1f;
            _slowTimer = 0f;
            ApplyStats(type);
            if (PathManager.Instance != null)
                transform.position = PathManager.Instance.GetPointAtDistance(DistanceTravelled);
        }

        private void Update()
        {
            if (PathManager.Instance == null || Time.deltaTime <= 0f) return;

            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f) _slowMultiplier = 1f;
            }

            float nextDistance = DistanceTravelled + moveSpeed * _slowMultiplier * Time.deltaTime;
            bool passedSelf = false;
            foreach (var ahead in ActiveBlooms)
            {
                if (ahead == this)
                {
                    passedSelf = true;
                    continue;
                }

                // When blooms share a position, the one activated first moves ahead.
                if (ahead.DistanceTravelled < DistanceTravelled ||
                    (ahead.DistanceTravelled == DistanceTravelled && passedSelf))
                    continue;

                float limit = ahead.DistanceTravelled - SpacingRadius - ahead.SpacingRadius;
                nextDistance = Mathf.Min(nextDistance, Mathf.Max(DistanceTravelled, limit));
            }
            DistanceTravelled = nextDistance;
            if (PathManager.Instance.IsReachedEnd(DistanceTravelled))
            {
                var game = GameManager.Instance;
                bool bossBreach = TryGetComponent(out BossBloomBehaviour boss) && boss.BreachFailsStage;
                game.TakeCoreDamage(bossBreach ? game.CurrentLives : (int)currentType);
                PoolManager.Instance.Despawn("Bloom", gameObject);
                return;
            }
            Vector3 position = PathManager.Instance.GetPointAtDistance(DistanceTravelled);
            if (BattleArt.Active != null)
                position.y += Mathf.Sin(Time.time * 5f + DistanceTravelled * .8f) * (currentType == BloomType.Moab ? .11f : .075f);
            if (BattleArt.Active != null)
                position.y += .11f;
            transform.position = position;
        }

        public void ApplySlow(float speedMultiplier, float duration)
        {
            _slowMultiplier = Mathf.Min(_slowMultiplier, speedMultiplier);
            _slowTimer = Mathf.Max(_slowTimer, duration);
        }

        public void TakeDamage(int dmg, DamageType dmgType)
        {
            if (!CanTakeDamage(dmgType)) return;

            currentHp -= dmg;
            GameManager.Instance.AddGold(1);

            if (currentHp <= 0)
            {
                BattleArt.Active?.Sound?.Play(currentType == BloomType.Moab ? SoundCue.Impact : SoundCue.Pop, transform.position.x);
                BattleArt.Active?.Impact(transform.position, _sr != null ? _sr.color : Color.white,
                    currentType == BloomType.Moab ? .75f : .27f);
                PoolManager.Instance.Spawn("PopEffect", transform.position, Quaternion.identity);
                if (currentType == BloomType.Red)
                {
                    BattleArt.Active?.Profile?.TrackDefeat();
                    PoolManager.Instance.Despawn("Bloom", gameObject);
                    return;
                }
                if (currentType == BloomType.Ceramic)
                {
                    QueueMinions(BloomType.Pink, 1, isCamo, isRegrow);
                    Initialize(BloomType.Pink, DistanceTravelled, isCamo, isRegrow);
                    return;
                }
                if (currentType == BloomType.Moab)
                {
                    BattleArt.Active?.Profile?.TrackDefeat();
                    bool scout = TryGetComponent(out BossBloomBehaviour boss) && boss.bossType == BossType.Scout;
                    QueueMinions(scout ? BloomType.Blue : BloomType.Ceramic, scout ? 3 : 4, isCamo, isRegrow);
                    PoolManager.Instance.Despawn("Bloom", gameObject);
                    return;
                }
                Initialize((BloomType)((int)currentType - 1), DistanceTravelled, isCamo, isRegrow);
            }
        }

        internal bool CanTakeDamage(DamageType type) =>
            currentType != BloomType.Lead || (type != DamageType.Sharp && type != DamageType.Frost);

        internal float DistanceToEdge(Vector3 center) =>
            Mathf.Max(0f, Vector3.Distance(center, transform.position) - HitRadius);

        internal bool CanBeTargeted(DamageType type, bool canSeeCamo) =>
            isActiveAndEnabled && (!isCamo || canSeeCamo) && CanTakeDamage(type);

        internal void QueueMinions(BloomType type, int count, bool camo = false, bool regrow = false)
        {
            var spawner = Spawner != null ? Spawner : FindAnyObjectByType<WaveSpawner>();
            spawner?.QueueMinions(type, count, DistanceTravelled, camo, regrow);
        }

        internal static float SpacingFor(BloomType type, BossType boss = BossType.None) => boss switch
        {
            BossType.Scout => 1.23f,
            BossType.Ironos => 1.45f,
            BossType.Ignis => 1.85f,
            BossType.None => type >= BloomType.Lead ? .64f : .53f,
            _ => 1.20f
        };

        internal static (int health, float speed, Color tint) StatsFor(BloomType type) => type switch
        {
            BloomType.Red => (2, 1.70f, Color.red),
            BloomType.Blue => (2, 1.90f, Color.blue),
            BloomType.Green => (3, 2.10f, Color.green),
            BloomType.Yellow => (3, 2.30f, Color.yellow),
            BloomType.Pink => (4, 2.55f, new Color(1f, .4f, .7f)),
            BloomType.Lead => (3, 1.50f, Color.gray),
            BloomType.Ceramic => (15, 1.85f, new Color(.75f, .45f, .2f)),
            _ => (200, 1.10f, new Color(.2f, .6f, 1f))
        };

        private void ApplyStats(BloomType type)
        {
            var stats = StatsFor(type);
            currentHp = MaxHealth = stats.health;
            moveSpeed = stats.speed;
            if (_sr != null) _sr.color = stats.tint;
            RefreshArtwork(false);
        }

        internal void RefreshArtwork(bool boss)
        {
            BattleArt art = BattleArt.Active;
            if (art == null || _sr == null) return;

            Color tint = _sr.color;
            string name = boss && TryGetComponent(out BossBloomBehaviour vessel)
                ? BossBloomBehaviour.Artwork(vessel.bossType) ?? "Airship"
                : ArtworkFor(currentType, art.StageIndex, isCamo);
            _sr.sprite = art.Sprite(name);
            if (!boss) art.Profile?.DiscoverEnemy(DiscoveryKey(name, currentType));
            _sr.drawMode = SpriteDrawMode.Simple;
            float height = boss ? (name == "Ignis" ? 1.19f : 1.04f) :
                currentType >= BloomType.Ceramic ? 1.03f : currentType == BloomType.Lead ? .98f : .87f;
            HitRadius = boss ? .78f : .53f;
            transform.localScale = Vector3.one * height;
            tint = name == "Bloom" ? Color.Lerp(tint, Color.white, .32f) : Color.white;
            if (boss && TryGetComponent(out BossBloomBehaviour behaviour))
            {
                transform.localScale *= behaviour.bossType == BossType.Scout ? 1.55f : 1.85f;
                tint = behaviour.bossType switch
                {
                    BossType.Vortex => new Color(.83f, .78f, 1f),
                    BossType.Glacies => new Color(.61f, .88f, 1f),
                    _ => Color.white
                };
            }
            if (isCamo) tint.a = .63f;
            _sr.color = tint;
        }
        internal static string DiscoveryKey(string artwork, BloomType type) =>
            artwork == "BalloonBanded" ? "Armored" :
            artwork.StartsWith("Balloon", System.StringComparison.Ordinal) ? $"Bloom:{type}" : artwork;

        internal static string BalloonArt(BloomType type) => type switch
        {
            BloomType.Red => "BalloonRed",
            BloomType.Blue => "BalloonBlue",
            BloomType.Green => "BalloonGreen",
            BloomType.Yellow => "BalloonYellow",
            _ => "BalloonPink"
        };

        internal static string ArtworkFor(BloomType type, int stage, bool camo)
        {
            if (stage >= 10 && stage < 20)
            {
                if (camo || type == BloomType.Pink) return "SwampWisp";
                if (type == BloomType.Green || type == BloomType.Yellow) return "SwampSlime";
            }
            if (stage >= 50 && stage < 60)
            {
                if (type == BloomType.Lead || type == BloomType.Ceramic) return "ReefCrab";
                if (type == BloomType.Pink || camo) return "ReefJelly";
            }
            return type switch
            {
                BloomType.Lead => stage >= 3 ? "StormBloom" : "BalloonBanded",
                BloomType.Ceramic => stage >= 6 ? "CrystalBloom" : "Ceramic",
                BloomType.Moab => "Cluster",
                _ => BalloonArt(type)
            };
        }
    }
}
