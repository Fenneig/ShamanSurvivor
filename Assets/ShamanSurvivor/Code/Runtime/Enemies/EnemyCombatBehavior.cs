using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct EnemyCombatBehavior : IComponentData
    {
        public EnemyCombatArchetype Archetype;
        public float PreferredDistance;
    }
}
