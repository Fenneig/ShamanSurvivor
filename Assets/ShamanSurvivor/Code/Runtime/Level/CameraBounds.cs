using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct CameraBounds : IComponentData
    {
        public bool Valid;
        public float2 Min;
        public float2 Max;
        public bool FollowsPlayer;
        public float2 FollowMinOffset;
        public float2 FollowMaxOffset;
    }
}
