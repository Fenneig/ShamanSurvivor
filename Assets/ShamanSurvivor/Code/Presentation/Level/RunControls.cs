using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class RunControls : MonoBehaviour
    {
        public void Pause() => Request(RunCommand.Pause);
        public void Resume() => Request(RunCommand.Resume);
        public void Exit() => Request(RunCommand.Exit);
        public void TestVictory() => Request(RunCommand.Victory);
        private static void Request(RunCommand command)
        {
            var world = World.DefaultGameObjectInjectionWorld;
            
            if (world == null || !world.IsCreated) 
                return;
            
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(ComponentType.ReadWrite<RunRequest>());
            
            if (query.CalculateEntityCount() != 1) 
                return;
            
            manager.SetComponentData(query.GetSingletonEntity(), new RunRequest { Command = command });
        }
    }
}
