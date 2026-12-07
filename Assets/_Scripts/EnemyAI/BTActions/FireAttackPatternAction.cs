using System;
using Turtinia.Combat.Bullets;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

namespace Turtinia.EnemyAI.BTActions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Fire Attack Pattern",
        description: "Fires one burst of the agent's attack pattern at the target through the BulletManager. " +
                     "The agent needs a PatternRunner with an Attack Pattern assigned.",
        story: "[Agent] fires its attack pattern at [Target]",
        category: "Action/Turtinia",
        id: "c3513468b5cb40babea63b05c8101018")]
    public partial class FireAttackPatternAction : Action
    {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<GameObject> Target;

        protected override Status OnStart()
        {
            if (Agent.Value == null || Target.Value == null)
            {
                return Status.Failure;
            }

            PatternRunner patternRunner = Agent.Value.GetComponentInChildren<PatternRunner>();
            if (patternRunner == null || patternRunner.AttackPattern == null)
            {
                Debug.LogWarning("Fire Attack Pattern: the agent needs a PatternRunner with an Attack Pattern.", Agent.Value);
                return Status.Failure;
            }

            // Stop walking to shoot, as the old Shoot At Target node did.
            NavMeshAgent navAgent = Agent.Value.GetComponentInChildren<NavMeshAgent>();
            if (navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.ResetPath();
            }

            patternRunner.SetAimTarget(Target.Value.transform);
            patternRunner.FireBurst(patternRunner.AttackPattern);
            return Status.Success;
        }
    }
}
