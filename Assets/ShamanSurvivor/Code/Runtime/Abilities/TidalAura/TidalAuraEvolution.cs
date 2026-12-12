using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public enum TidalAuraEvolutionKind : byte
    {
        None, OceanStorm, TidalWave, DeepPressure
    }

    public struct TidalAuraEvolution : IComponentData
    {
        public TidalAuraEvolutionKind Kind;
    }
}