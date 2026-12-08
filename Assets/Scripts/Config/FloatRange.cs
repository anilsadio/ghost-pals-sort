using System;
using UnityEngine;

namespace GhostPalsSort.Config
{
    // An inclusive min..max pair edited as one field. The owning ScriptableObject calls Clamped() in OnValidate.
    [Serializable]
    public struct FloatRange
    {
        public float Min;
        public float Max;

        public FloatRange(float min, float max)
        {
            Min = min;
            Max = max;
        }

        public float Random() => UnityEngine.Random.Range(Min, Max);

        // Keeps Min at or above floor and Max at or above Min.
        public FloatRange Clamped(float floor)
        {
            float min = Mathf.Max(floor, Min);
            return new FloatRange(min, Mathf.Max(min, Max));
        }
    }
}
