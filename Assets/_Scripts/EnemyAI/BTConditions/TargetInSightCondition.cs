using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Turtinia.EnemyAI.BTConditions
{
    [MovedFrom(true, sourceNamespace: "Turtinia.EnemyAI", sourceAssembly: "Assembly-CSharp")]
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Target In Sight",
        category: "Conditions/Turtinia",
        story: "[Agent] sees [Target] within [SightRange] in [FieldOfViewAngle] cone. Has awareness of [AwarenessRadius]m, with" +
               " probe radius [ProbeRadius], and can see the target is [CanSeeTarget]",
        id: "5c1e8a3f7b2d4e6a9f0b1c2d3e4f5a6b")]
    public partial class TargetInSightCondition : Condition
    {
        private const int MAX_HITS = 16;

        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<float> SightRange = new(20f);
        [SerializeReference] public BlackboardVariable<bool> CanSeeTarget = new(true);
        [SerializeReference] public BlackboardVariable<float> EyeHeight = new(1.3f);
        [SerializeReference] public BlackboardVariable<float> TargetChestHeight = new(1.3f);
        [SerializeReference] public BlackboardVariable<float> FieldOfViewAngle = new(360f);
        [SerializeReference] public BlackboardVariable<float> AwarenessRadius = new(0f);
        [SerializeReference] public BlackboardVariable<float> ProbeRadius = new(0f);

        private static readonly RaycastHit[] _hits = new RaycastHit[MAX_HITS];

        public override bool IsTrue()
        {
            return CanSee() == CanSeeTarget.Value;
        }

        private bool CanSee()
        {
            if (Agent.Value == null || Target.Value == null) return false;

            Transform agent = Agent.Value.transform;
            Transform target = Target.Value.transform;

            Vector3 flatOffset = target.position - agent.position;
            flatOffset.y = 0f;
            float flatSqr = flatOffset.sqrMagnitude;
            if (flatSqr > SightRange.Value * SightRange.Value) return false;
            if (!IsInsideCone(agent, flatOffset, flatSqr)) return false;

            Vector3 eye = agent.position + Vector3.up * EyeHeight.Value;
            Vector3 chest = target.position + Vector3.up * TargetChestHeight.Value;
            Vector3 toTarget = chest - eye;
            float distance = toTarget.magnitude;
            if (distance < 0.001f) return true;

            Vector3 direction = toTarget / distance;
            int count = ProbeRadius.Value > 0f
                ? Physics.SphereCastNonAlloc(
                    eye, ProbeRadius.Value, direction, _hits, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(
                    eye, direction, _hits, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            // Find the nearest hit that isn't the agent itself.
            float nearest = float.MaxValue;
            Transform nearestHit = null;
            for (int i = 0; i < count; i++)
            {
                Transform hit = _hits[i].transform;
                if (hit.IsChildOf(agent)) continue;
                if (_hits[i].distance < nearest)
                {
                    nearest = _hits[i].distance;
                    nearestHit = hit;
                }
            }

            // Nothing hit. Clear line of sight to target and/or target does not have collider..
            if (nearestHit == null) return true;
            return nearestHit.IsChildOf(target);
        }

        private bool IsInsideCone(Transform agent, Vector3 flatOffset, float flatSqr)
        {
            float fieldOfView = FieldOfViewAngle.Value;
            if (fieldOfView >= 360f) return true;

            float awareness = AwarenessRadius.Value;
            if (awareness > 0f && flatSqr <= awareness * awareness) return true;

            Vector3 forward = agent.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f || flatSqr < 0.0001f) return true;

            return Vector3.Angle(forward, flatOffset) <= fieldOfView * 0.5f;
        }
    }
}
