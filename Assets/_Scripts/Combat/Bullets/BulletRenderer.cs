using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Turtinia.Combat.Bullets
{
    internal sealed class BulletRenderer
    {
        private const int MAX_INSTANCES_PER_DRAW = 1023;

        private readonly int _maxBullets;
        private readonly int _drawLayer;
        private readonly List<BulletTypeRuntime> _bulletTypes = new();
        private readonly Dictionary<BulletTypeDefinition, int> _typeIndexByDefinition = new();
        private readonly Dictionary<BulletMeshShape, Mesh> _meshesByShape = new();
        private readonly List<Mesh> _ownedMeshes = new();

        public BulletRenderer(int maxBullets, int drawLayer)
        {
            _maxBullets = maxBullets;
            _drawLayer = drawLayer;
        }

        public BulletTypeRuntime this[int typeIndex] => _bulletTypes[typeIndex];

        public int GetTypeIndex(BulletTypeDefinition definition)
        {
            if (_typeIndexByDefinition.TryGetValue(definition, out int typeIndex)) return typeIndex;

            _bulletTypes.Add(CreateRuntime(definition));
            typeIndex = _bulletTypes.Count - 1;
            _typeIndexByDefinition.Add(definition, typeIndex);
            return typeIndex;
        }

        public void Draw(Bullet[] bullets, int bulletCount)
        {
            foreach (BulletTypeRuntime bulletType in _bulletTypes)
            {
                bulletType.InstanceCount = 0;
            }

            for (int bulletIndex = 0; bulletIndex < bulletCount; bulletIndex++)
            {
                ref Bullet bullet = ref bullets[bulletIndex];
                BulletTypeRuntime bulletType = _bulletTypes[bullet.BulletTypeIndex];
                bulletType.InstanceMatrices[bulletType.InstanceCount++] =
                    Matrix4x4.TRS(bullet.Position, Quaternion.LookRotation(bullet.Direction), bulletType.DrawScale);
            }

            foreach (BulletTypeRuntime bulletType in _bulletTypes)
            {
                for (int firstInstance = 0; firstInstance < bulletType.InstanceCount; firstInstance += MAX_INSTANCES_PER_DRAW)
                {
                    int instancesInThisDraw = Mathf.Min(MAX_INSTANCES_PER_DRAW, bulletType.InstanceCount - firstInstance);
                    Graphics.RenderMeshInstanced(bulletType.RenderParams, bulletType.Mesh, 0,
                        bulletType.InstanceMatrices, instancesInThisDraw, firstInstance);
                }
            }
        }

        public void Release()
        {
            foreach (BulletTypeRuntime bulletType in _bulletTypes)
            {
                if (bulletType.Material != null) Object.Destroy(bulletType.Material);
            }
            foreach (Mesh ownedMesh in _ownedMeshes)
            {
                if (ownedMesh != null) Object.Destroy(ownedMesh);
            }
        }

        private BulletTypeRuntime CreateRuntime(BulletTypeDefinition definition)
        {
            Material sourceMaterial = definition.Material;
            if (sourceMaterial == null)
            {
                Shader fallbackShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (fallbackShader == null)
                {
                    Debug.LogError($"{definition.name} has no Material and the URP Unlit shader was not found.", definition);
                    fallbackShader = Shader.Find("Sprites/Default");
                }
                else
                {
                    Debug.LogWarning($"{definition.name} has no Material. Using URP Unlit as a stand-in.", definition);
                }
                sourceMaterial = new Material(fallbackShader);
            }

            Material drawMaterial = new Material(sourceMaterial) { enableInstancing = true };
            if (drawMaterial.HasProperty("_BaseColor")) drawMaterial.SetColor("_BaseColor", definition.BaseColor);
            if (drawMaterial.HasProperty("_Color")) drawMaterial.SetColor("_Color", definition.BaseColor);
            if (drawMaterial.HasProperty("_EmissionColor"))
            {
                drawMaterial.EnableKeyword("_EMISSION");
                drawMaterial.SetColor("_EmissionColor", definition.GlowColor);
            }

            RenderParams drawParams = new RenderParams(drawMaterial)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                layer = _drawLayer,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f)
            };

            bool usesBoxHitbox = definition.Hitbox == BulletHitbox.OrientedBox;
            return new BulletTypeRuntime
            {
                Definition = definition,
                UsesBoxHitbox = usesBoxHitbox,
                SphereHitRadius = definition.SphereHitRadius,
                BoxHitHalfExtents = definition.BoxHalfExtents,
                WallProbeDistance = usesBoxHitbox ? definition.BoxHalfExtents.z : definition.SphereHitRadius,
                Mesh = GetMesh(definition.MeshShape),
                Material = drawMaterial,
                RenderParams = drawParams,
                DrawScale = definition.Size,
                InstanceMatrices = new Matrix4x4[_maxBullets]
            };
        }

        private Mesh GetMesh(BulletMeshShape shape)
        {
            if (_meshesByShape.TryGetValue(shape, out Mesh mesh)) return mesh;

            switch (shape)
            {
                case BulletMeshShape.Sphere:
                    mesh = GetPrimitiveMesh(PrimitiveType.Sphere);
                    break;
                case BulletMeshShape.Cube:
                    mesh = GetPrimitiveMesh(PrimitiveType.Cube);
                    break;
                default:
                    mesh = CreatePyramidMesh();
                    _ownedMeshes.Add(mesh);
                    break;
            }

            _meshesByShape.Add(shape, mesh);
            return mesh;
        }

        private static Mesh GetPrimitiveMesh(PrimitiveType primitive)
        {
            GameObject temporaryObject = GameObject.CreatePrimitive(primitive);
            Mesh mesh = temporaryObject.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temporaryObject);
            return mesh;
        }

        private static Mesh CreatePyramidMesh()
        {
            Vector3 backBottomLeft = new(-0.5f, -0.5f, -0.5f);
            Vector3 backTopLeft = new(-0.5f, 0.5f, -0.5f);
            Vector3 backTopRight = new(0.5f, 0.5f, -0.5f);
            Vector3 backBottomRight = new(0.5f, -0.5f, -0.5f);
            Vector3 frontTip = new(0f, 0f, 0.5f);

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddTriangle(vertices, triangles, backBottomLeft, backTopLeft, frontTip);
            AddTriangle(vertices, triangles, backTopLeft, backTopRight, frontTip);
            AddTriangle(vertices, triangles, backTopRight, backBottomRight, frontTip);
            AddTriangle(vertices, triangles, backBottomRight, backBottomLeft, frontTip);
            AddTriangle(vertices, triangles, backBottomLeft, backTopLeft, backTopRight);
            AddTriangle(vertices, triangles, backBottomLeft, backTopRight, backBottomRight);

            var mesh = new Mesh { name = "BulletPyramid" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTriangle(List<Vector3> vertices, List<int> triangles,
            Vector3 cornerA, Vector3 cornerB, Vector3 cornerC)
        {
            if (Vector3.Dot(Vector3.Cross(cornerB - cornerA, cornerC - cornerA), (cornerA + cornerB + cornerC) / 3f) < 0f)
            {
                (cornerB, cornerC) = (cornerC, cornerB);
            }

            int firstVertexIndex = vertices.Count;
            vertices.Add(cornerA);
            vertices.Add(cornerB);
            vertices.Add(cornerC);
            triangles.Add(firstVertexIndex);
            triangles.Add(firstVertexIndex + 1);
            triangles.Add(firstVertexIndex + 2);
        }
    }
}
