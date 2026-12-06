using System;
using Turtinia.Combat;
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
        name: "Shoot At Target",
        description: "Fires one EnemyProjectile prefab at the target.",
        story: "[Agent] shoots [ProjectilePrefab] at [Target]",
        category: "Action/Turtinia",
        id: "d75e7c66856b42c999bdde91431727cd")]
    public partial class ShootAtTargetAction : Action
    {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<GameObject> ProjectilePrefab;
        [SerializeReference] public BlackboardVariable<float> ProjectileSpeed = new(8f);
        [SerializeReference] public BlackboardVariable<float> ProjectileLifetime = new(4f);
        [SerializeReference] public BlackboardVariable<float> ChestHeight = new(1.3f);

        protected override Status OnStart()
        {
            if (Agent.Value == null || Target.Value == null || ProjectilePrefab.Value == null)
            {
                return Status.Failure;
            }

            Transform agent = Agent.Value.transform;

            NavMeshAgent navAgent = Agent.Value.GetComponentInChildren<NavMeshAgent>();
            if (navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.ResetPath();
            }

            Vector3 chestOffset = Vector3.up * ChestHeight.Value;
            Vector3 spawnPosition = agent.position + chestOffset;
            Vector3 aimPoint = Target.Value.transform.position + chestOffset;
            Vector3 direction = aimPoint - spawnPosition;
            if (direction.sqrMagnitude < 0.0001f) return Status.Failure;

            // TODO: Replace Instantiate with the projectile pool / BulletManager once it exists.
            GameObject projectileObject = UnityEngine.Object.Instantiate(
                ProjectilePrefab.Value, spawnPosition, Quaternion.LookRotation(direction));

            if (projectileObject.TryGetComponent(out EnemyProjectile projectile))
            {
                projectile.Launch(ProjectileSpeed.Value, ProjectileLifetime.Value);
            }
            else
            {
                Debug.LogWarning($"{ProjectilePrefab.Value.name} has no EnemyProjectile component.", Agent.Value);
            }

            return Status.Success;
        }
    }
}
