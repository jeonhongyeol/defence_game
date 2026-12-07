using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class ActorMotion : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private float _attackAt = -1f;
        private float _direction;

        internal void Configure(SpriteRenderer renderer)
        {
            _renderer = renderer;
            _baseScale = transform.localScale;
            _baseRotation = transform.localRotation;
        }

        internal void AttackToward(Vector3 position)
        {
            _direction = position.x < transform.position.x ? -1f : 1f;
            _renderer.flipX = _direction < 0f;
            _attackAt = Time.time;
        }

        private void LateUpdate()
        {
            if (_renderer == null) return;
            float phase = Mathf.Repeat(Time.time * 1.65f + transform.position.x, Mathf.PI * 2f);
            float punch = Mathf.Max(0f, 1f - (Time.time - _attackAt) * 5f);
            transform.localScale = Vector3.Scale(_baseScale,
                new Vector3(1f + punch * .09f, 1f + Mathf.Sin(phase) * .028f - punch * .075f, 1f));
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, -_direction * punch * 9f);
        }
    }
}
