using Turtinia.Player;
using UnityEngine;

namespace Turtinia.Level
{
    // Stage completion (GDD: heal 5 on stage completion). The stage is complete when the boss dies, so call
    // CompleteStage from an EventListener on the OnBossDeath channel. Put both on an object that is active when the
    // scene loads, because a listener on an inactive object never registers.
    //
    // TODO: the Stage Complete screen ("The seal has been broken") and the Unlocked Relics screen are not built.
    // They can listen to the same OnBossDeath channel with their own EventListener.
    public class StageCompletion : MonoBehaviour
    {
        [Tooltip("Health restored on completing the stage. GDD: 5.")]
        [SerializeField, Min(0f)] private float _healthRestored = 5f;

        private bool _isCompleted;

        public void CompleteStage()
        {
            if (_isCompleted) return;
            _isCompleted = true;

            PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth == null)
            {
                Debug.LogWarning("StageCompletion: no PlayerHealth found, so nothing was restored.", this);
                return;
            }
            if (playerHealth.Current <= 0f) return;

            playerHealth.Restore(_healthRestored);
        }
    }
}
