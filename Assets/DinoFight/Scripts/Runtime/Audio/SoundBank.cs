using System;
using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.Audio
{
    [CreateAssetMenu(menuName = "DinoFight/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable]
        public sealed class CueEntry
        {
            public SoundCue cue;
            public AudioClip[] variants;
            [Range(0f, 1f)] public float volume = 1f;
            [Range(0f, 0.3f)] public float pitchJitter = 0.04f;
        }

        [Serializable]
        public sealed class MusicEntry
        {
            public MusicTrack track;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.6f;
            public bool loop = true;
        }

        [SerializeField] private List<CueEntry> cues = new();
        [SerializeField] private List<MusicEntry> music = new();

        public bool TryGetCue(SoundCue cue, out CueEntry entry)
        {
            entry = cues.Find(e => e.cue == cue);
            return entry != null && entry.variants.Length > 0;
        }

        public bool TryGetMusic(MusicTrack track, out MusicEntry entry)
        {
            entry = music.Find(e => e.track == track);
            return entry != null && entry.clip != null;
        }
    }
}
