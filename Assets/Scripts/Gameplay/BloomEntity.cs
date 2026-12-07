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
        private SpriteRenderer _outerLayer;
        internal float HitRadius { get; private set; } = .45f;
        private float _slowMultiplier = 1f;
        private float _slowTimer = 0f;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (BattleArt.Active != null && _sr != null)
            {
                _outerLayer = BattleArt.Active.Place("Bloom", transform.position, .5f, 7, transform);
                _outerLayer.transform.localPosition = new Vector3(-.065f, -.03f);
                BattleArt.Active.Shadow(transform.position + Vector3.down * .2f, .58f, transform);
            }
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
            DistanceTravelled = startDist;
            isCamo = camo;
            isRegrow = regrow;
            _slowMultiplier = 1f;
            _slowTimer = 0f;
            ApplyStats(type);
            if (PathManager.Instance != null)
                transform.position = PathManager.Instance.GetPointAtDistance(startDist);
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
            if (currentType == BloomType.Lead && (dmgType == DamageType.Sharp || dmgType == DamageType.Frost))
                return;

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
                    SpawnChild(BloomType.Pink, DistanceTravelled - 0.15f);
                    Initialize(BloomType.Pink, DistanceTravelled + 0.15f, isCamo, isRegrow);
                    return;
                }
                if (currentType == BloomType.Moab)
                {
                    BattleArt.Active?.Profile?.TrackDefeat();
                    bool scout = TryGetComponent(out BossBloomBehaviour boss) && boss.bossType == BossType.Scout;
                    int count = scout ? 3 : 4;
                    for (int i = 0; i < count; i++)
                        SpawnChild(scout ? BloomType.Blue : BloomType.Ceramic, DistanceTravelled - i * .31f);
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
            if (_outerLayer == null) return;

            _outerLayer.enabled = !boss && name.StartsWith("Balloon", System.StringComparison.Ordinal) &&
                currentType >= BloomType.Blue && currentType <= BloomType.Pink;
            if (_outerLayer.enabled)
            {
                _outerLayer.sprite = art.Sprite(BalloonArt((BloomType)((int)currentType - 1)));
                _outerLayer.transform.localScale = Vector3.one * .90f;
                _outerLayer.transform.localPosition = new Vector3(0f, -.08f);
                _outerLayer.color = new Color(1f, 1f, 1f, tint.a * .88f);
            }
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
