using Turtinia.Combat;
using UnityEngine;

namespace Turtinia.Events
{
    [CreateAssetMenu(menuName = "Events/ResourceChangeEventChannel")]
    public class ResourceChangeEventChannel : EventChannel<Resource>
    {
        // Resource values are state: a HUD that loads after the player should still show current health/mana.
        protected override bool ReplayLastValueOnRegister => true;
    }
}