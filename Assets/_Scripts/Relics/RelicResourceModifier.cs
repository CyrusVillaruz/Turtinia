using System;
using Turtinia.Combat;
using UnityEngine;

namespace Turtinia.Relics
{
    [Serializable]
    public struct RelicResourceModifier
    {
        public ResourceType Resource;
        public ResourceStatType Stat;
        [Tooltip("Percent as a fraction: 0.25 = +25%, -0.4 = -40%.")]
        public float Percent;
    }
}
