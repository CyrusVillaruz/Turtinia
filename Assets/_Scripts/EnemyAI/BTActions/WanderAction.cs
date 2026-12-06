using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

namespace Turtinia.EnemyAI.BTActions
{
    [MovedFrom(true, sourceNamespace: "Turtinia.EnemyAI", sourceAssembly: "Assembly-CSharp")]
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Wander",
        description: "Moves the agent to a random NavMesh point near its spawn position.",
        story: "[Agent] wanders within [Radius] m of its spawn",
        category: "Action/Turtinia",
        id: "1eab99b6986d4a43952d6f0d43209e8f")]
    public partial class WanderAction : Action
    {
        private const int MAX_SAMPLE_ATTEMPTS = 5;

        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<float> Radius = new(8f);
        [SerializeReference] public BlackboardVariable<float> Speed = new(2f);

        private NavMeshAgent _navAgent;
        [CreateProperty] private Vector3 _homePosition;
        [CreateProperty] private bool _hasHome;

        protected override Status OnStart()
        {
            if (Agent.Value == null) return Status.Failure;

            _navAgent = Agent.Value.GetComponentInChildren<NavMeshAgent>();
            if (_navAgent == null || !_navAgent.isOnNavMesh) return Status.Failure;

            if (!_hasHome)
            {
                _homePosition = Agent.Value.transform.position;
                _hasHome = true;
            }

            if (!TryGetRandomPoint(out Vector3 destination)) return Status.Failure;

            _navAgent.speed = Speed.Value;
            _navAgent.SetDestination(destination);
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (_navAgent == null) return Status.Failure;
            if (_navAgent.pathPending) return Status.Running;

            return _navAgent.remainingDistance <= _navAgent.stoppingDistance + 0.1f
                ? Status.Success
                : Status.Running;
        }

        protected override void OnEnd()
        {
            if (_navAgent != null && _navAgent.isOnNavMesh)
            {
                _navAgent.ResetPath();
            }
        }

        private bool TryGetRandomPoint(out Vector3 point)
        {
            for (int i = 0; i < MAX_SAMPLE_ATTEMPTS; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * Radius.Value;
                Vector3 candidate = _homePosition + new Vector3(offset.x, 0f, offset.y);

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    point = hit.position;
                    return true;
                }
            }

            point = _homePosition;
            return false;
        }
    }
}
