using UnityEngine;

namespace Turtinia.Combat.Bullets
{
    internal static class BulletHitTest
    {
        // Does the bullet come within reachMetres of a vertical segment (axisX, axisZ, from axisBottomY to axisTopY)?
        // The player capsule axis is vertical, so horizontal and vertical gaps can be measured separately.
        // For a sphere reach is added to the bullet radius; for a box reach is the gap to the box surface.
        public static bool IsWithin(in Bullet bullet, BulletTypeRuntime bulletType,
            float axisX, float axisZ, float axisBottomY, float axisTopY, float reachMetres)
        {
            float offsetX = axisX - bullet.Position.x;
            float offsetZ = axisZ - bullet.Position.z;

            if (!bulletType.UsesBoxHitbox)
            {
                float verticalGap = IntervalGap(bullet.Position.y, bullet.Position.y, axisBottomY, axisTopY);
                float maxCenterDistance = bulletType.SphereHitRadius + reachMetres;
                return offsetX * offsetX + offsetZ * offsetZ + verticalGap * verticalGap <= maxCenterDistance * maxCenterDistance;
            }

            // Box turned to face its (flat, unit) direction. Right is (dir.z, -dir.x).
            float forwardDistance = offsetX * bullet.Direction.x + offsetZ * bullet.Direction.z;
            float rightDistance = offsetX * bullet.Direction.z - offsetZ * bullet.Direction.x;
            float sideGap = Mathf.Max(0f, Mathf.Abs(rightDistance) - bulletType.BoxHitHalfExtents.x);
            float forwardGap = Mathf.Max(0f, Mathf.Abs(forwardDistance) - bulletType.BoxHitHalfExtents.z);
            float boxVerticalGap = IntervalGap(
                bullet.Position.y - bulletType.BoxHitHalfExtents.y, bullet.Position.y + bulletType.BoxHitHalfExtents.y,
                axisBottomY, axisTopY);
            return sideGap * sideGap + forwardGap * forwardGap + boxVerticalGap * boxVerticalGap <= reachMetres * reachMetres;
        }

        // Distance between two ranges on one axis: 0 if they overlap.
        private static float IntervalGap(float firstMin, float firstMax, float secondMin, float secondMax)
        {
            return Mathf.Max(0f, Mathf.Max(firstMin - secondMax, secondMin - firstMax));
        }
    }
}
