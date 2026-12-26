using Unity.Entities;
namespace ShamanSurvivor.Runtime
{
    public enum StunVisualKind : byte { None, Petrification }
    public struct Stun : IComponentData { public float RemainingDuration; public StunVisualKind VisualKind; }
}
