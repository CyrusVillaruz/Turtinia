using Turtinia.Interfaces;
using UnityEngine;

namespace Turtinia.Combat
{
    // Straight-flying enemy shot aimed at where the player was when fired (no homing).
    // Damages only the player; is stopped by solid level geometry; ignores enemies and triggers.
    // Interim: enemy bullets move to the BulletManager once it exists.
    public class EnemyProjectile : MonoBehaviour
    {
        private const float DAMAGE = 1f;            // GDD: every enemy projectile deals 1 damage.
        private const string PLAYER_TAG = "Player";

        [SerializeField] private float _knockbackDistance = 1f; // GDD: 1-unit knockback on hit.

        private float _speed;
        private float _despawnAt;

        public void Launch(float speed, float lifetime)
        {
            _speed = speed;
            _despawnAt = Time.time + lifetime;
        }

        private void Update()
        {
            if (Time.time >= _despawnAt)
            {
                Despawn();
                return;
            }
            transform.position += transform.forward * (_speed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger) return;

            // Pass through enemies (including the shooter) so they never hit each other.
            if (other.GetComponentInParent<IDamageable>() is Component damageable)
            {
                if (!damageable.CompareTag(PLAYER_TAG)) return;

                if (((IDamageable)damageable).TakeDamage(DAMAGE))
                {
                    damageable.GetComponent<IKnockbackable>()?.Knockback(transform.forward, _knockbackDistance);
                }
            }

            // Hit the player or solid level geometry.
            Despawn();
        }

        // TODO: Return to the projectile pool / BulletManager instead of destroying.
        private void Despawn()
        {
            Destroy(gameObject);
        }
    }
}
