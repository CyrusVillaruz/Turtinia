using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Turtinia.EnemyAI.BTConditions
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Target Distance",
        category: "Conditions/Turtinia",
        story: "distance from [Agent] to [Target] [Operator] [Range]",
        id: "eef03266f094429ea2b111ec4e957ae4")]
    public partial class TargetDistanceCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [Comparison(comparisonType: ComparisonType.All)]
        [SerializeReference] public BlackboardVariable<ConditionOperator> Operator;
        [SerializeReference] public BlackboardVariable<float> Range;

        public override bool IsTrue()
        {
            if (Agent.Value == null || Target.Value == null) return false;

            Vector3 offset = Target.Value.transform.position - Agent.Value.transform.position;
            offset.y = 0f;
            return ConditionUtils.Evaluate(offset.magnitude, Operator, Range.Value);
        }
    }
}
