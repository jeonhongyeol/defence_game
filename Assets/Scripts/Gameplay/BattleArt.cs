using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class BattleArt : MonoBehaviour
    {
        internal static BattleArt Active { get; private set; }
        internal int StageIndex { get; set; }
        internal ArmoryProfile Profile { get; set; }
        internal BattleSound Sound { get; set; }

        private readonly Dictionary<string, Sprite> _sprites = new();
        private readonly Dictionary<string, Texture2D> _textures = new();
        private readonly List<Particle> _particles = new();

        private sealed class Particle
        {
            public SpriteRenderer Renderer;
            public Color Color;
            public float Remaining;
            public float Duration;
            public float Size;
            public float Growth;
            public Vector3 Velocity;
        }

        private void Awake() => Active = this;

        private void OnDestroy()
        {
            if (Active == this) Active = null;
            foreach (var sprite in _sprites.Values) Destroy(sprite);
        }

        internal Texture2D Texture(string name)
        {
            if (_textures.TryGetValue(name, out Texture2D texture)) return texture;
            texture = Resources.Load<Texture2D>($"Battle/{name}");
            _textures.Add(name, texture);
            return texture;
        }

        internal Sprite Sprite(string name)
        {
            if (_sprites.TryGetValue(name, out Sprite sprite)) return sprite;
            var texture = Texture(name);
            if (texture == null) return null;
            sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(.5f, .5f), texture.height, 0, SpriteMeshType.FullRect);
            _sprites.Add(name, sprite);
            return sprite;
        }

        internal SpriteRenderer Place(string name, Vector3 position, float height, int order,
            Transform parent = null)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent != null ? parent : transform);
            item.transform.position = position;
            item.transform.localScale = Vector3.one * height;
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite(name);
            renderer.sortingOrder = order;
            return renderer;
        }

        internal SpriteRenderer Shadow(Vector3 position, float size, Transform parent = null)
        {
            var renderer = Place("Shadow", position, size, -4, parent);
            renderer.transform.localScale = new Vector3(size, size * .42f, 1f);
            renderer.color = new Color(.025f, .064f, .050f, .82f);
            return renderer;
        }

        internal void Attack(Vector3 position, Vector3 target, Color tint, bool strong)
        {
            Vector3 direction = target - position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Emit("Glow", position, tint, strong ? 1.05f : .65f, 1.5f, .19f, Vector3.zero, 0f);
            Emit("Glow", position, Color.white, .37f, 1.1f, .12f, direction.normalized, angle);
            if (strong)
                Emit("Ring", position, tint, .5f, 2.4f, .28f, Vector3.zero, 0f);
        }

        internal void SwordStrike(Vector3 origin, Vector3 target)
        {
            Vector3 direction = (target - origin).normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Color fire = AttackColor(DamageType.Fire);
            Emit("SwordArc", origin + direction * .36f, Color.white, 1.26f, 1.68f, .27f,
                direction * 1.8f, angle);
            Emit("Glow", target, new Color(1f, .94f, .69f), .74f, 1.18f, .22f, Vector3.zero, 0f);
            Emit("Ring", target, fire, .36f, .95f, .25f, Vector3.zero, 0f);
            for (int i = 1; i <= 3; i++)
            {
                float progress = i * .25f;
                Emit("Glow", Vector3.Lerp(origin, target, progress), fire, .24f, .12f, .18f,
                    direction * (1f + progress), 0f);
            }
        }

        internal void ProjectileGlint(Vector3 position, DamageType type)
        {
            Color tint = AttackColor(type);
            Emit("Glow", position, tint, type == DamageType.Explosion ? .38f : .25f, .10f, .17f, Vector3.zero, 0f);
        }

        internal void FrostNova(Vector3 position, float range)
        {
            Emit("FrostShot", position, new Color(.76f, .94f, 1f), .8f, 2.6f, .48f, Vector3.zero, 20f);
            Impact(position, AttackColor(DamageType.Frost), range * .82f);
        }

        internal void Impact(Vector3 position, Color tint, float radius)
        {
            Emit("Ring", position, tint, radius, radius * 2.9f, .4f, Vector3.zero, 0f);
            Emit("Glow", position, tint, radius * 1.7f, radius * 2f, .32f, Vector3.zero, 0f);
            for (int i = 0; i < 5; i++)
            {
                float angle = (i / 5f) * Mathf.PI * 2f;
                Vector3 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Emit("Glow", position, Color.Lerp(tint, Color.white, .35f), .3f, .12f, .34f,
                    direction * radius * 2.6f, 0f);
            }
        }

        private void Emit(string spriteName, Vector3 position, Color tint, float size, float growth,
            float duration, Vector3 velocity, float angle)
        {
            var particle = _particles.Find(item => item.Remaining <= 0f);
            if (particle == null)
            {
                if (_particles.Count >= (Profile != null && Profile.LowEffects ? 30 : 96)) return;
                particle = new Particle { Renderer = Place(spriteName, position, size, 24) };
                _particles.Add(particle);
            }

            SpriteRenderer renderer = particle.Renderer;
            renderer.sprite = Sprite(spriteName);
            renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            renderer.transform.localScale = Vector3.one * size;
            renderer.color = tint;
            renderer.enabled = true;
            particle.Color = tint;
            particle.Duration = duration;
            particle.Remaining = duration;
            particle.Size = size;
            particle.Growth = growth;
            particle.Velocity = velocity;
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            foreach (var particle in _particles)
            {
                if (particle.Remaining <= 0f) continue;
                particle.Remaining -= delta;
                SpriteRenderer renderer = particle.Renderer;
                renderer.enabled = particle.Remaining > 0f;
                if (!renderer.enabled) continue;

                float ratio = particle.Remaining / particle.Duration;
                renderer.transform.localScale = Vector3.one * Mathf.Lerp(particle.Growth, particle.Size, ratio);
                renderer.transform.position += particle.Velocity * delta;
                Color color = particle.Color;
                color.a *= ratio * ratio;
                renderer.color = color;
            }
        }

        internal static Color AttackColor(DamageType type) => type switch
        {
            DamageType.Frost => new Color(.35f, .85f, 1f),
            DamageType.Magic => new Color(.72f, .48f, 1f),
            DamageType.Explosion => new Color(1f, .44f, .14f),
            DamageType.Fire => new Color(1f, .56f, .12f),
            _ => new Color(1f, .88f, .37f)
        };
    }
}
