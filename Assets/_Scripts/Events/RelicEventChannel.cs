using Turtinia.Relics;
using UnityEngine;

namespace Turtinia.Events
{
    // Raised when the player obtains a relic. For the Unlocked Relics screen, the HUD and audio.
    // A one-shot event: a listener that registers later is not told about relics obtained earlier.
    [CreateAssetMenu(menuName = "Events/RelicEventChannel")]
    public class RelicEventChannel : EventChannel<RelicDefinition> {}
}
