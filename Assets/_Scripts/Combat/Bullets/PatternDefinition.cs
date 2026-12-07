using UnityEngine;
using UnityEngine.Serialization;

namespace Turtinia.Combat
{
    public enum PatternAim
    {
        // Base angle points at the player at the moment each burst is fired.
        AtPlayer,

        // Base angle is a fixed world angle (0 = +Z). With 4 or 8 bullets over 360 degrees this gives the
        // GDD 4-Direction and 8-Direction Line patterns.
        Cardinal
    }

    public enum PatternLayout
    {
        // Bullets leave the emitter at different angles (Radial, Fan, Spiral, 4/8-Direction Line).
        Angular,

        // Bullets leave side by side, all in the same direction (a wall or Line of bullets).
        Parallel
    }

    public enum PatternHeight
    {
        // Bullets travel at the player's chest height.
        Chest,

        // Bullets stay at ground height.
        Ground
    }

    public enum PatternIndicatorShape
    {
        // Picks the shape from the pattern: a single bullet or a Parallel layout gives a Line, an arc below 360
        // gives a Fan, up to 8 bullets over 360 degrees gives one Line per bullet, and more gives a Circle.
        Auto,

        // Wedge over the arc of the burst (GDD fan indicator).
        Fan,

        // Disc around the emitter (GDD circle indicator).
        Circle,

        // Strip along the firing direction, one per bullet direction (GDD line indicator).
        Line
    }

    // One burst shape plus how often it repeats. How long a pattern runs (1 s indicator, 5 s firing,
    // 3 s cooldown) belongs to the boss state machine, not here.
    //
    // How the GDD patterns map onto these fields (all numbers are starting values to tune):
    //   Radial:           Angular, 360 arc, N bullets
    //   Spiral:           Radial with a non-zero Angle Step Per Burst (and usually Cardinal aim)
    //   Fan:              Angular, arc below 360, N bullets, AtPlayer
    //   Line:             Parallel, N bullets with spacing (N = 1 and a short interval gives a stream), Chest height
    //   4-Direction Line: Angular, 360 arc, 4 bullets, Cardinal aim (a short interval makes each direction a line)
    //   8-Direction Line: same with 8 bullets
    [CreateAssetMenu(menuName = "Combat/Pattern Definition", fileName = "NewPattern")]
    public class PatternDefinition : ScriptableObject
    {
        // Arcs within this many degrees of 360 count as a full circle.
        public const float FULL_CIRCLE_TOLERANCE = 0.01f;

        [Header("Bullet")]
        [SerializeField] private BulletTypeDefinition _bulletType;
        [Tooltip("Metres per second (placeholder, to tune). Player walks at 2 m/s and sprints at 2.8 m/s.")]
        [FormerlySerializedAs("_speed")]
        [SerializeField, Min(0.1f)] private float _bulletSpeed = 6f;
        [Tooltip("Seconds before a bullet disappears on its own (placeholder, to tune).")]
        [FormerlySerializedAs("_lifetime")]
        [SerializeField, Min(0.1f)] private float _bulletLifetime = 8f;

        [Header("Burst shape")]
        [FormerlySerializedAs("_layout")]
        [SerializeField] private PatternLayout _burstLayout = PatternLayout.Angular;
        [SerializeField, Min(1)] private int _bulletsPerBurst = 8;
        [Tooltip("Angular layout only. 360 spreads bullets evenly around the emitter; less is a fan centred on the base angle.")]
        [SerializeField, Range(0f, 360f)] private float _arcDegrees = 360f;
        [Tooltip("Parallel layout only. Gap in metres between neighbouring bullets.")]
        [SerializeField, Min(0f)] private float _lineSpacing = 1f;

        [Header("Aim")]
        [FormerlySerializedAs("_aim")]
        [SerializeField] private PatternAim _aimMode = PatternAim.AtPlayer;
        [Tooltip("Degrees added to the base angle. 0 = +Z, clockwise seen from above.")]
        [SerializeField] private float _startAngle;
        [Tooltip("Random error in degrees added to the base angle of every burst.")]
        [SerializeField, Min(0f)] private float _inaccuracyDegrees;

        [Header("Repeat")]
        [Tooltip("Seconds between bursts while the pattern is playing (placeholder, to tune).")]
        [FormerlySerializedAs("_interval")]
        [SerializeField, Min(0.02f)] private float _burstInterval = 0.5f;
        [Tooltip("Degrees the base angle turns after every burst. Non-zero makes a spiral.")]
        [SerializeField] private float _angleStepPerBurst;

        [Header("Spawn")]
        [FormerlySerializedAs("_height")]
        [SerializeField] private PatternHeight _spawnHeight = PatternHeight.Chest;
        [Tooltip("Bullets start this far from the emitter, in metres, so they do not appear inside it.")]
        [SerializeField, Min(0f)] private float _spawnRadius;

        [Header("Indicator")]
        [Tooltip("Warning shape drawn on the ground before the pattern fires. Auto picks one from the pattern.")]
        [SerializeField] private PatternIndicatorShape _indicatorShape = PatternIndicatorShape.Auto;

        public BulletTypeDefinition BulletType => _bulletType;
        public float BulletSpeed => _bulletSpeed;
        public float BulletLifetime => _bulletLifetime;
        public PatternLayout BurstLayout => _burstLayout;
        public int BulletsPerBurst => _bulletsPerBurst;
        public float ArcDegrees => _arcDegrees;
        public float LineSpacing => _lineSpacing;
        public PatternAim AimMode => _aimMode;
        public float StartAngle => _startAngle;
        public float InaccuracyDegrees => _inaccuracyDegrees;
        public float BurstInterval => _burstInterval;
        public float AngleStepPerBurst => _angleStepPerBurst;
        public PatternHeight SpawnHeight => _spawnHeight;
        public float SpawnRadius => _spawnRadius;
        public PatternIndicatorShape IndicatorShape => _indicatorShape;

        public bool IsFullCircle => _arcDegrees >= 360f - FULL_CIRCLE_TOLERANCE;

        // Angular layout: degrees to add to the base angle for bullet number bulletIndex. A full circle spreads
        // bullets evenly; a smaller arc is centred on the base angle.
        public float GetAngleOffset(int bulletIndex)
        {
            if (IsFullCircle)
            {
                return bulletIndex * (_arcDegrees / _bulletsPerBurst);
            }
            if (_bulletsPerBurst == 1)
            {
                return 0f;
            }
            return -_arcDegrees * 0.5f + bulletIndex * (_arcDegrees / (_bulletsPerBurst - 1));
        }

        // Parallel layout: metres to the right (negative = left) of the centre line for bullet number bulletIndex.
        public float GetSidewaysOffset(int bulletIndex)
        {
            return (bulletIndex - (_bulletsPerBurst - 1) * 0.5f) * _lineSpacing;
        }
    }
}
