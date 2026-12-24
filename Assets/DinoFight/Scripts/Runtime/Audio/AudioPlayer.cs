using DinoFight.Core;
using UnityEngine;

namespace DinoFight.Audio
{
    /// <summary>Reproduce lo que se pide por el canal. Sobrevive a los cambios de escena.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class AudioPlayer : MonoBehaviour
    {
        private const int Voices = 12;
        private const float FadeSpeed = 1.8f;

        [SerializeField] private AudioChannel channel;
        [SerializeField] private SoundBank bank;
        [SerializeField] private GameSettings settings;

        private AudioSource[] _voices;
        private AudioSource _music;
        private int _next;
        private SoundBank.MusicEntry _current;
        private SoundBank.MusicEntry _pending;
        private float _fade = 1f;

        private void Awake()
        {
            if (!channel.TryClaim(this))
            {
                Destroy(gameObject);
                return;
            }
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _voices[i] = CreateSource();
            _music = CreateSource();
            channel.CueRequested += PlayCue;
            channel.MusicRequested += PlayMusic;
        }

        private void OnDestroy()
        {
            channel.CueRequested -= PlayCue;
            channel.MusicRequested -= PlayMusic;
        }

        private void Update()
        {
            bool switching = _pending != null && _pending != _current;
            _fade = Mathf.MoveTowards(_fade, switching ? 0f : 1f, FadeSpeed * Time.unscaledDeltaTime);
            if (switching && (_fade <= 0f || _current == null)) StartPending();
            if (_current != null) _music.volume = _current.volume * settings.MusicVolume * _fade;
        }

        private void PlayCue(SoundCue cue)
        {
            if (!bank.TryGetCue(cue, out SoundBank.CueEntry entry)) return;
            AudioSource voice = _voices[_next];
            _next = (_next + 1) % Voices;
            voice.pitch = 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            voice.volume = entry.volume * settings.EffectsVolume;
            voice.clip = entry.variants[Random.Range(0, entry.variants.Length)];
            voice.Play();
        }

        private void PlayMusic(MusicTrack track)
        {
            if (bank.TryGetMusic(track, out SoundBank.MusicEntry entry)) _pending = entry;
        }

        private void StartPending()
        {
            _current = _pending;
            _fade = 1f;
            _music.clip = _current.clip;
            _music.loop = _current.loop;
            _music.volume = _current.volume * settings.MusicVolume;
            _music.Play();
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
