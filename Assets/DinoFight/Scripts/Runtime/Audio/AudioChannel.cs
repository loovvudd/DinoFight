using System;
using UnityEngine;

namespace DinoFight.Audio
{
    /// <summary>
    /// Canal por el que cualquier sistema pide sonidos sin conocer quién los reproduce.
    /// </summary>
    [CreateAssetMenu(menuName = "DinoFight/Audio Channel")]
    public sealed class AudioChannel : ScriptableObject
    {
        [NonSerialized] private AudioPlayer _player;

        public event Action<SoundCue> CueRequested;
        public event Action<MusicTrack> MusicRequested;

        public void PlayCue(SoundCue cue)
        {
            if (cue != SoundCue.None) CueRequested?.Invoke(cue);
        }

        public void PlayMusic(MusicTrack track) => MusicRequested?.Invoke(track);

        /// <summary>El primer reproductor en llegar se queda; los de escenas posteriores se descartan.</summary>
        public bool TryClaim(AudioPlayer player)
        {
            if (_player != null && _player != player) return false;
            _player = player;
            return true;
        }
    }
}
