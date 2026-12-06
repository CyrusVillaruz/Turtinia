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
        name: "Track Target Position",
        description: "Records the target's position every frame. Runs until aborted.",
        story: "Track [Target] into [LastKnownPosition] and [HasLastKnownPosition]",
        category: "Action/Turtinia",
        id: "ca367a72251d4faf8a8b3b5ca9c48af3")]
    public partial class TrackTargetPositionAction : Action
    {
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;
        [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;

        protected override Status OnStart()
        {
            return Record() ? Status.Running : Status.Failure;
        }

        protected override Status OnUpdate()
        {
            return Record() ? Status.Running : Status.Failure;
        }

        private bool Record()
        {
            if (Target.Value == null) return false;

            LastKnownPosition.Value = Target.Value.transform.position;
            HasLastKnownPosition.Value = true;
            return true;
        }
    }
}
