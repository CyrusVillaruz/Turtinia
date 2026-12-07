using UnityEngine;
using UnityEngine.Serialization;

namespace Turtinia.Combat
{
    public enum BulletMeshShape
    {
        Sphere,
        Pyramid,
        Cube
    }

    public enum BulletHitbox
    {
        Sphere,
        OrientedBox
    }

    [CreateAssetMenu(menuName = "Combat/Bullet Type Definition", fileName = "NewBulletType")]
    public class BulletTypeDefinition : ScriptableObject
    {
        [Header("Shape")]
        [SerializeField] private BulletMeshShape _meshShape = BulletMeshShape.Sphere;

        [Tooltip("Width x Height x Length in metres. Length runs along the direction of travel. " +
                 "Default bullets are torso-sized.")]
        [SerializeField] private Vector3 _size = new(0.5f, 0.5f, 0.5f);

        [Header("Hitbox")]
        [Tooltip("Sphere for default bullets, Oriented Box for Sword Slash, Dagger and Scythe.")]
        [SerializeField] private BulletHitbox _hitbox = BulletHitbox.Sphere;

        [Tooltip("Hitbox size relative to the visible size. Lower is more forgiving.")]
        [SerializeField, Range(0.1f, 1f)] private float _hitboxScale = 1f;

        [Header("Look")]
        [Tooltip("Any URP Lit or Unlit material. The manager makes a copy with GPU instancing enabled, " +
                 "so the original asset is not changed.")]
        [SerializeField] private Material _material;
        [FormerlySerializedAs("_color")]
        [SerializeField] private Color _baseColor = Color.white;

        [Tooltip("Glow colour (HDR). Black means no glow. Only works if the material has an emission slot.")]
        [SerializeField, ColorUsage(false, true)] private Color _glowColor = Color.black;

        public BulletMeshShape MeshShape => _meshShape;
        public Vector3 Size => _size;
        public BulletHitbox Hitbox => _hitbox;
        public Material Material => _material;
        public Color BaseColor => _baseColor;
        public Color GlowColor => _glowColor;

        public float SphereHitRadius => Mathf.Max(_size.x, _size.y, _size.z) * 0.5f * _hitboxScale;

        public Vector3 BoxHalfExtents => _size * (0.5f * _hitboxScale);

        private void OnValidate()
        {
            _size = Vector3.Max(_size, Vector3.one * 0.01f);
        }
    }
}
