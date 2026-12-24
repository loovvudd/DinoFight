using DinoFight.Audio;
using UnityEngine;

namespace DinoFight.Data
{
    [CreateAssetMenu(menuName = "DinoFight/Stage")]
    public sealed class StageDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private string hint;
        [SerializeField] private string sceneName;
        [SerializeField] private Sprite thumbnail;
        [SerializeField] private MusicTrack music = MusicTrack.Jungle;

        public string DisplayName => displayName;
        public string Hint => hint;
        public string SceneName => sceneName;
        public Sprite Thumbnail => thumbnail;
        public MusicTrack Music => music;
    }
}
