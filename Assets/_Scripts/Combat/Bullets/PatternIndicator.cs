using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Turtinia.Combat
{
    // Draws the warning shape on the ground before a pattern fires (GDD: fan, circle and line indicators).
    // The shape follows the muzzle but keeps the aim it was given, so it shows where the first burst will go.
    // Put it on the same object as a PatternRunner; the runner shows and hides it.
    public class PatternIndicator : MonoBehaviour
    {
        public enum IndicatorColorSource
        {
            // Use the colour set on the indicator material (for example red). Only the opacity is animated.
            Material,

            // Use the colour of the pattern's bullet type, so each pattern is warned in its own bullet colour.
            BulletType
        }

        private const int MAX_AUTO_LINES = 8;               // Auto: more bullets than this over 360 degrees draws a circle.
        private const float SEGMENT_DEGREES = 7.5f;         // Curve smoothness of fans and circles.
        private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");
        private static readonly int COLOR_ID = Shader.PropertyToID("_Color");

        [Tooltip("A transparent material that reads _BaseColor. Leave empty for a plain transparent URP Unlit.")]
        [SerializeField] private Material _material;
        [Tooltip("Where the warning colour comes from. Material keeps the colour you set on the material.")]
        [SerializeField] private IndicatorColorSource _colorSource = IndicatorColorSource.Material;
        [Tooltip("Longest the shape reaches, in metres (placeholder, to tune). Shorter bullet travel is used if less.")]
        [SerializeField, Min(1f)] private float _maxRange = 20f;
        [Tooltip("Opacity when the warning starts and just before the pattern fires (placeholders, to tune).")]
        [SerializeField, Range(0f, 1f)] private float _startAlpha = 0.15f;
        [SerializeField, Range(0f, 1f)] private float _endAlpha = 0.6f;
        [Tooltip("Lift above the ground so the shape does not flicker against the floor.")]
        [SerializeField, Min(0f)] private float _heightAboveGround = 0.05f;

        // One drawn piece: a unit mesh turned to a yaw, pushed out from the muzzle, and scaled.
        private struct IndicatorPiece
        {
            public Mesh Mesh;
            public float YawDegrees;
            public float StartDistance;
            public Vector3 Scale;
        }

        private readonly List<IndicatorPiece> _pieces = new();
        private readonly Dictionary<int, Mesh> _sectorMeshesByArc = new();
        private Mesh _stripMesh;
        private Material _drawMaterial;
        private bool _isDrawMaterialOwned;
        private MaterialPropertyBlock _colorBlock;

        private Transform _origin;
        private float _pivotHeightAboveGround;
        private Color _baseColor;
        private float _durationSeconds;
        private float _elapsedSeconds;

        public bool IsShowing { get; private set; }

        // Starts showing the warning for the given seconds. aimAngleDegrees is the base direction (0 = +Z,
        // clockwise from above). The indicator hides itself when the time is up.
        public void Show(PatternDefinition pattern, Transform origin, float pivotHeightAboveGround,
            float aimAngleDegrees, float seconds)
        {
            if (pattern == null || pattern.BulletType == null || origin == null || seconds <= 0f)
            {
                Hide();
                return;
            }

            EnsureResources();
            BuildPieces(pattern, aimAngleDegrees);

            _origin = origin;
            _pivotHeightAboveGround = pivotHeightAboveGround;
            _baseColor = _colorSource == IndicatorColorSource.BulletType
                ? pattern.BulletType.BaseColor
                : GetMaterialColor(_drawMaterial);
            _durationSeconds = seconds;
            _elapsedSeconds = 0f;
            IsShowing = true;
        }

        public void Hide()
        {
            IsShowing = false;
            _pieces.Clear();
        }

        private void Update()
        {
            if (!IsShowing) return;
            if (_origin == null)
            {
                Hide();
                return;
            }

            _elapsedSeconds += Time.deltaTime;
            if (_elapsedSeconds >= _durationSeconds)
            {
                Hide();
                return;
            }

            Color drawColor = _baseColor;
            drawColor.a = Mathf.Lerp(_startAlpha, _endAlpha, _elapsedSeconds / _durationSeconds);
            _colorBlock.SetColor(BASE_COLOR_ID, drawColor);
            _colorBlock.SetColor(COLOR_ID, drawColor);

            var renderParams = new RenderParams(_drawMaterial)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                layer = gameObject.layer,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f),
                matProps = _colorBlock
            };

            Vector3 originPosition = _origin.position;
            float groundHeightY = originPosition.y - _pivotHeightAboveGround + _heightAboveGround;
            Vector3 groundOrigin = new(originPosition.x, groundHeightY, originPosition.z);

            foreach (IndicatorPiece piece in _pieces)
            {
                Quaternion rotation = Quaternion.Euler(0f, piece.YawDegrees, 0f);
                Vector3 position = groundOrigin + rotation * Vector3.forward * piece.StartDistance;
                Graphics.RenderMesh(renderParams, piece.Mesh, 0, Matrix4x4.TRS(position, rotation, piece.Scale));
            }
        }

        private void OnDestroy()
        {
            if (_isDrawMaterialOwned && _drawMaterial != null) Destroy(_drawMaterial);
            if (_stripMesh != null) Destroy(_stripMesh);
            foreach (Mesh sectorMesh in _sectorMeshesByArc.Values)
            {
                if (sectorMesh != null) Destroy(sectorMesh);
            }
        }

        private void EnsureResources()
        {
            _colorBlock ??= new MaterialPropertyBlock();
            if (_drawMaterial != null) return;

            if (_material != null)
            {
                _drawMaterial = _material;
                return;
            }

            _drawMaterial = CreateFallbackMaterial();
            _isDrawMaterialOwned = true;
        }

        // The colour set on the material, read from the property URP shaders use for it.
        private static Color GetMaterialColor(Material material)
        {
            if (material.HasProperty(BASE_COLOR_ID)) return material.GetColor(BASE_COLOR_ID);
            if (material.HasProperty(COLOR_ID)) return material.GetColor(COLOR_ID);
            return Color.white;
        }

        // Transparent, two-sided URP Unlit. Untested: if it renders solid or pink, assign a transparent
        // material to the Material slot instead.
        private static Material CreateFallbackMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogError("PatternIndicator: URP Unlit shader not found. Assign a Material.");
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader) { name = "PatternIndicatorFallback" };
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        private void BuildPieces(PatternDefinition pattern, float aimAngleDegrees)
        {
            _pieces.Clear();

            float range = Mathf.Min(pattern.BulletSpeed * pattern.BulletLifetime, _maxRange);
            float bulletWidth = pattern.BulletType.Size.x;
            int bulletCount = Mathf.Max(1, pattern.BulletsPerBurst);

            switch (ResolveShape(pattern))
            {
                case PatternIndicatorShape.Fan:
                    AddRoundPiece(pattern.ArcDegrees, aimAngleDegrees, range);
                    break;

                case PatternIndicatorShape.Circle:
                    AddRoundPiece(360f, aimAngleDegrees, range);
                    break;

                default:
                    if (pattern.BurstLayout == PatternLayout.Parallel)
                    {
                        // One wide strip covering every bullet of the row.
                        float rowWidth = (bulletCount - 1) * pattern.LineSpacing + bulletWidth;
                        AddStripPiece(aimAngleDegrees, pattern.SpawnRadius, range, rowWidth);
                    }
                    else
                    {
                        // One strip per bullet direction.
                        for (int bulletIndex = 0; bulletIndex < bulletCount; bulletIndex++)
                        {
                            AddStripPiece(aimAngleDegrees + pattern.GetAngleOffset(bulletIndex),
                                pattern.SpawnRadius, range, bulletWidth);
                        }
                    }
                    break;
            }
        }

        private static PatternIndicatorShape ResolveShape(PatternDefinition pattern)
        {
            if (pattern.IndicatorShape != PatternIndicatorShape.Auto) return pattern.IndicatorShape;

            if (pattern.BurstLayout == PatternLayout.Parallel || pattern.BulletsPerBurst <= 1)
            {
                return PatternIndicatorShape.Line;
            }
            if (!pattern.IsFullCircle)
            {
                return PatternIndicatorShape.Fan;
            }
            return pattern.BulletsPerBurst <= MAX_AUTO_LINES ? PatternIndicatorShape.Line : PatternIndicatorShape.Circle;
        }

        // A wedge (or a full disc for 360) centred on yawDegrees, reaching out to range metres.
        private void AddRoundPiece(float arcDegrees, float yawDegrees, float range)
        {
            _pieces.Add(new IndicatorPiece
            {
                Mesh = GetSectorMesh(arcDegrees),
                YawDegrees = yawDegrees,
                StartDistance = 0f,
                Scale = new Vector3(range, 1f, range)
            });
        }

        // A strip of the given width along yawDegrees, from startDistance out to range metres.
        private void AddStripPiece(float yawDegrees, float startDistance, float range, float width)
        {
            _pieces.Add(new IndicatorPiece
            {
                Mesh = GetStripMesh(),
                YawDegrees = yawDegrees,
                StartDistance = startDistance,
                Scale = new Vector3(width, 1f, Mathf.Max(0.1f, range - startDistance))
            });
        }

        // Unit strip lying flat: 1 m wide, 1 m long, starting at the origin and pointing along +Z.
        private Mesh GetStripMesh()
        {
            if (_stripMesh != null) return _stripMesh;

            _stripMesh = new Mesh { name = "IndicatorStrip" };
            _stripMesh.SetVertices(new[]
            {
                new Vector3(-0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 1f),
                new Vector3(0.5f, 0f, 1f), new Vector3(0.5f, 0f, 0f)
            });
            _stripMesh.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            _stripMesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);   // Wound so the top face points up.
            _stripMesh.RecalculateBounds();
            return _stripMesh;
        }

        // Unit wedge lying flat, centred on +Z and spanning arcDegrees. 360 gives a full disc.
        private Mesh GetSectorMesh(float arcDegrees)
        {
            int arcKey = Mathf.Clamp(Mathf.RoundToInt(arcDegrees), 1, 360);
            if (_sectorMeshesByArc.TryGetValue(arcKey, out Mesh cachedMesh) && cachedMesh != null) return cachedMesh;

            int segmentCount = Mathf.Max(1, Mathf.CeilToInt(arcKey / SEGMENT_DEGREES));
            var vertices = new Vector3[segmentCount + 2];
            var normals = new Vector3[segmentCount + 2];
            var triangles = new int[segmentCount * 3];

            vertices[0] = Vector3.zero;
            normals[0] = Vector3.up;
            for (int segmentIndex = 0; segmentIndex <= segmentCount; segmentIndex++)
            {
                float angleRadians = (-arcKey * 0.5f + arcKey * segmentIndex / (float)segmentCount) * Mathf.Deg2Rad;
                vertices[segmentIndex + 1] = new Vector3(Mathf.Sin(angleRadians), 0f, Mathf.Cos(angleRadians));
                normals[segmentIndex + 1] = Vector3.up;
            }
            for (int segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
            {
                triangles[segmentIndex * 3] = 0;
                triangles[segmentIndex * 3 + 1] = segmentIndex + 1;
                triangles[segmentIndex * 3 + 2] = segmentIndex + 2;
            }

            var mesh = new Mesh { name = $"IndicatorSector{arcKey}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            _sectorMeshesByArc[arcKey] = mesh;
            return mesh;
        }
    }
}
