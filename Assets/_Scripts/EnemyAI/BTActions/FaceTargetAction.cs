using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Action = Unity.Behavior.Action;

namespace Turtinia.EnemyAI.BTActions
{
    [MovedFrom(true, sourceNamespace: "Turtinia.EnemyAI", sourceAssembly: "Assembly-CSharp")]
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Face Target",
        description: "Keeps turning the agent toward the target. Runs until aborted.",
        story: "[Agent] faces [Target]",
        category: "Action/Turtinia",
        id: "b0f0887c142640f294c4512c8e950ad9")]
    public partial class FaceTargetAction : Action
    {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<float> TurnSpeed = new(360f);

        protected override Status OnStart()
        {
            if (Agent.Value == null || Target.Value == null) return Status.Failure;
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (Agent.Value == null || Target.Value == null) return Status.Failure;

            Transform agent = Agent.Value.transform;
            Vector3 direction = Target.Value.transform.position - agent.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return Status.Running;

            Quaternion goal = Quaternion.LookRotation(direction);
            agent.rotation = Quaternion.RotateTowards(agent.rotation, goal, TurnSpeed.Value * Time.deltaTime);
            return Status.Running;
        }
    }
}
