using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class ActorMotion : MonoBehaviour
    {
        internal const float SwordWindup = .12f;
        private const float SwordRecovery = .23f;
        private SpriteRenderer _renderer;
        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private Vector3 _basePosition;
        private float _attackAt = float.NegativeInfinity;
        private Vector2 _direction;
        private bool _sword;

        internal void Configure(SpriteRenderer renderer)
        {
            _renderer = renderer;
            _baseScale = renderer.transform.localScale;
            _baseRotation = renderer.transform.localRotation;
            _basePosition = renderer.transform.localPosition;
        }

        internal void AttackToward(Vector3 position, bool sword = false)
        {
            FaceToward(position);
            _attackAt = Time.time;
            _sword = sword;
        }

        internal void FaceToward(Vector3 position)
        {
            _direction = (position - transform.position).normalized;
            if (_renderer != null && Mathf.Abs(_direction.x) > .001f)
                _renderer.flipX = _direction.x < 0f;
        }

        private void LateUpdate()
        {
            if (_renderer == null) return;

            Transform visual = _renderer.transform;
            float elapsed = Time.time - _attackAt;
            if (_sword)
            {
                float swing = elapsed < SwordWindup
                    ? -.24f * Mathf.SmoothStep(0f, 1f, elapsed / SwordWindup)
                    : .48f * (1f - Mathf.SmoothStep(0f, 1f, (elapsed - SwordWindup) / SwordRecovery));
                visual.localPosition = _basePosition + (Vector3)_direction * swing;
                visual.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, -_direction.x * swing * 36f);
                return;
            }

            float punch = Mathf.Max(0f, 1f - elapsed * 5f);
            visual.localScale = Vector3.Scale(_baseScale, new Vector3(1f + punch * .09f, 1f - punch * .075f, 1f));
            visual.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, -_direction.x * punch * 9f);
        }
    }
}
