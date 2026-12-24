using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.Data
{
    /// <summary>Contenido disponible: la interfaz se construye a partir de estas listas.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Catalog")]
    public sealed class GameCatalog : ScriptableObject
    {
        [SerializeField] private List<FighterDefinition> fighters = new();
        [SerializeField] private List<StageDefinition> stages = new();
        [SerializeField] private List<CpuProfile> cpuProfiles = new();
        [SerializeField] private CpuProfile trainingProfile;

        public IReadOnlyList<FighterDefinition> Fighters => fighters;
        public IReadOnlyList<StageDefinition> Stages => stages;
        public IReadOnlyList<CpuProfile> CpuProfiles => cpuProfiles;
        public CpuProfile TrainingProfile => trainingProfile;
    }
}
