using UnityEngine;

namespace Turtinia.Combat.Bullets
{
    internal struct Bullet
    {
        public Vector3 Position;
        public Vector3 Direction;
        public float Speed;
        public float RemainingLifetime;
        public int BulletTypeIndex;
        public Vector3 LastWallCheckPosition;
        public int WallCheckFrameOffset;
        public bool HasEnteredDodgeRange;
    }
    
    internal sealed class BulletTypeRuntime
    {
        public BulletTypeDefinition Definition;
        public bool UsesBoxHitbox;
        public float SphereHitRadius;
        public Vector3 BoxHitHalfExtents;
        public float WallProbeDistance;

        public Mesh Mesh;
        public Material Material;
        public RenderParams RenderParams;
        public Vector3 DrawScale;
        public Matrix4x4[] InstanceMatrices;
        public int InstanceCount;
    }
}
