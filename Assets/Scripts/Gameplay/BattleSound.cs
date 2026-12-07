using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class BattleSound : MonoBehaviour
    {
        private ArmoryProfile _profile;
        private AudioSource _music;
        private AudioSource _effects;
        private AudioClip _musicClip;
        private AudioClip _effectClip;
        private float _lastEffect = -1f;

        internal void Configure(ArmoryProfile profile)
        {
            _profile = profile;
            _music = gameObject.AddComponent<AudioSource>();
            _effects = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.volume = .26f;
            _effects.volume = .19f;
            const int rate = 16000;
            var music = new float[rate * 8];
            float[] notes = { 130.81f, 98f, 110f, 87.31f };
            for (int i = 0; i < music.Length; i++)
            {
                float t = i / (float)rate;
                float root = notes[(int)(t / 2f)];
                float phase = Mathf.PI * 2f * t;
                float blend = Mathf.Sin(Mathf.PI * (t % 2f) * .5f);
                music[i] = (.13f * Mathf.Sin(phase * root) + .085f * Mathf.Sin(phase * root * 1.5f) +
                    .047f * Mathf.Sin(phase * root * 2.5f)) * blend * blend;
            }

            var effect = new float[rate / 8];
            for (int i = 0; i < effect.Length; i++)
            {
                float t = i / (float)rate;
                float phase = i / (float)effect.Length;
                effect[i] = Mathf.Sin(t * (455f - phase * 210f) * Mathf.PI * 2f) * (1f - phase) * phase;
            }
            _musicClip = AudioClip.Create("Astral ambience", music.Length, 1, rate, false);
            _effectClip = AudioClip.Create("Astral impact", effect.Length, 1, rate, false);
            _musicClip.SetData(music, 0);
            _effectClip.SetData(effect, 0);
            _music.clip = _musicClip;
            ApplySettings();
        }

        internal void ApplySettings()
        {
            if (_profile.Music && !_music.isPlaying) _music.Play();
            else if (!_profile.Music && _music.isPlaying) _music.Pause();
            _effects.mute = !_profile.Effects;
            Application.targetFrameRate = _profile.LowEffects ? 30 : 60;
        }

        internal void Effect()
        {
            if (!_profile.Effects || Time.unscaledTime < _lastEffect + .11f) return;
            _lastEffect = Time.unscaledTime;
            _effects.PlayOneShot(_effectClip);
        }

        private void OnDestroy()
        {
            if (_musicClip != null) Destroy(_musicClip);
            if (_effectClip != null) Destroy(_effectClip);
        }
    }
}
