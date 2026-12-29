using Unity.Entities;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(TransformSystemGroup))]
    public partial class GameSimulationSystemGroup : ComponentSystemGroup
    {
        private EntityQuery _gameFlowQuery;
        private EntityQuery _runQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            _gameFlowQuery = GetEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            _runQuery = GetEntityQuery(ComponentType.ReadOnly<RunState>());
        }

        protected override void OnUpdate()
        {
            if (!_runQuery.IsEmptyIgnoreFilter &&
                !RunTransitionUtility.CanSimulate(_runQuery.GetSingleton<RunState>()))
                return;
            
            if (!_gameFlowQuery.IsEmptyIgnoreFilter &&
                _gameFlowQuery.GetSingleton<GameFlowState>().Phase != GamePhase.Playing) 
                return;
           
            base.OnUpdate();
        }
    }

    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(GameSimulationSystemGroup))]
    public partial class GameMetaSystemGroup : ComponentSystemGroup
    {
        private EntityQuery _runQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            _runQuery = GetEntityQuery(ComponentType.ReadOnly<RunState>());
        }

        protected override void OnUpdate()
        {
            if (!_runQuery.IsEmptyIgnoreFilter &&
                !RunTransitionUtility.CanSimulate(_runQuery.GetSingleton<RunState>()))
                return;
            
            base.OnUpdate();
        }
    }

    [UpdateInGroup(typeof(GameSimulationSystemGroup), OrderFirst = true)]
    public partial class GameInputSystemGroup : ComponentSystemGroup { }

    [UpdateInGroup(typeof(GameSimulationSystemGroup))]
    [UpdateAfter(typeof(GameInputSystemGroup))]
    [UpdateAfter(typeof(GameMovementSystemGroup))]
    [UpdateBefore(typeof(GameSpatialSystemGroup))]
    public partial class GameSpawnSystemGroup : ComponentSystemGroup { }

    [UpdateInGroup(typeof(GameSimulationSystemGroup))]
    [UpdateAfter(typeof(GameInputSystemGroup))]
    public partial class GameMovementSystemGroup : ComponentSystemGroup { }

    [UpdateInGroup(typeof(GameSimulationSystemGroup))]
    [UpdateAfter(typeof(GameMovementSystemGroup))]
    public partial class GameSpatialSystemGroup : ComponentSystemGroup { }

    [UpdateInGroup(typeof(GameSimulationSystemGroup))]
    [UpdateAfter(typeof(GameSpatialSystemGroup))]
    public partial class GameSeparationSystemGroup : ComponentSystemGroup { }

    [UpdateInGroup(typeof(GameSimulationSystemGroup))]
    [UpdateAfter(typeof(GameSeparationSystemGroup))]
    public partial class GameAbilitySystemGroup : ComponentSystemGroup { }

    [UpdateInGroup(typeof(GameSimulationSystemGroup), OrderLast = true)]
    [UpdateAfter(typeof(GameAbilitySystemGroup))]
    public partial class GameCombatSystemGroup : ComponentSystemGroup { }
}
