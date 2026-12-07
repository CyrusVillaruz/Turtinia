using Turtinia.Combat.Bullets;
using UnityEngine;

namespace Turtinia.BossAI
{
    // Attach to child object with a PatternRunner. Represents an extra firing point on a boss. Refer to the 
    // "8051-curtain-engine" game architecture C++ SDL project for an example usage~.
    [RequireComponent(typeof(PatternRunner))]
    public class BossEmitter : MonoBehaviour
    {
        [Tooltip("Unique within this boss. Matches the Emitter Id of a BossAttack emission.")]
        [SerializeField] private string _id;

        private PatternRunner _runner;

        public string Id => _id;

        public PatternRunner Runner
        {
            get
            {
                if (_runner == null)
                {
                    _runner = GetComponent<PatternRunner>();
                }
                return _runner;
            }
        }
    }
}
