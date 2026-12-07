using UnityEngine;

namespace AstralGuardians.Gameplay
{
    internal enum MusicMode { World, Battle, Boss }
    internal enum SoundCue { Bow, Cannon, Ice, Magic, Pop, Impact, Alert, Wave, Win, Loss, Confirm, Sword }

    public sealed class BattleSound : MonoBehaviour
    {
        private static readonly float[] CueVolume = { .24f, .33f, .23f, .20f, .24f, .28f, .57f, .28f, .45f, .41f, .31f, .39f };
        private readonly AudioSource[] _music = new AudioSource[2];
        private readonly AudioSource[] _voices = new AudioSource[8];
        private readonly AudioClip[] _tracks = new AudioClip[3];
        private readonly AudioClip[] _clips = new AudioClip[CueVolume.Length];
        private readonly float[] _lastCue = new float[CueVolume.Length];
        private ArmoryProfile _profile;
        private int _activeTrack;
        private int _nextVoice;
        private int _musicMode = -1;
        private bool _paused;

        internal void Configure(ArmoryProfile profile)
        {
            _profile = profile;
            for (int i = 0; i < _music.Length; i++)
            {
                _music[i] = gameObject.AddComponent<AudioSource>();
                _music[i].playOnAwake = false;
                _music[i].loop = true;
                _music[i].volume = 0f;
            }
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }
            for (int i = 0; i < _lastCue.Length; i++) _lastCue[i] = float.NegativeInfinity;
            SetMusic(MusicMode.World);
            ApplySettings();
        }

        internal void SetMusic(MusicMode mode)
        {
            int index = (int)mode;
            if (index == _musicMode) return;

            _tracks[index] ??= Resources.Load<AudioClip>($"Audio/{mode}Theme");
            if (_tracks[index] == null) return;
            _musicMode = index;
            _activeTrack = 1 - _activeTrack;
            var player = _music[_activeTrack];
            player.Stop();
            player.clip = _tracks[index];
            player.volume = 0f;
            if (_profile.Music) player.Play();
        }

        internal void SetPaused(bool paused) => _paused = paused;

        internal void ApplySettings()
        {
            foreach (var voice in _voices) voice.mute = !_profile.Effects;
            if (_profile.Music && !_music[_activeTrack].isPlaying && _music[_activeTrack].clip != null)
                _music[_activeTrack].Play();
            Application.targetFrameRate = _profile.LowEffects ? 30 : 60;
        }

        private void Update()
        {
            if (_profile == null) return;
            for (int i = 0; i < _music.Length; i++)
            {
                AudioSource source = _music[i];
                float target = _profile.Music && i == _activeTrack ? (_paused ? .14f : .43f) : 0f;
                source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * .85f);
                if (target == 0f && source.volume == 0f && source.isPlaying) source.Stop();
            }
        }

        internal void Effect() => Play(SoundCue.Confirm);

        internal void Play(SoundCue cue, float x = 0f)
        {
            int index = (int)cue;
            float now = Time.unscaledTime;
            if (!_profile.Effects || now - _lastCue[index] < (cue == SoundCue.Pop ? .065f : .10f)) return;
            _lastCue[index] = now;
            _clips[index] ??= Resources.Load<AudioClip>($"Audio/{cue}");
            if (_clips[index] == null) return;
            AudioSource voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Length;
            voice.Stop();
            voice.clip = _clips[index];
            voice.volume = CueVolume[index];
            voice.panStereo = Mathf.Clamp(x * .075f, -.49f, .49f);
            voice.pitch = cue <= SoundCue.Impact ? Random.Range(.92f, 1.08f) : 1f;
            voice.Play();
        }

        internal static SoundCue CueFor(DamageType type) => type switch
        {
            DamageType.Explosion => SoundCue.Cannon,
            DamageType.Frost => SoundCue.Ice,
            DamageType.Magic => SoundCue.Magic,
            DamageType.Fire => SoundCue.Impact,
            _ => SoundCue.Bow
        };
    }
}
