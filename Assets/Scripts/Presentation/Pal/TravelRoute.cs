using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // Where a Pal is at a given progress (0..1) of one motion, in its tube anchor's local space. Board-local depth:
    // negative z = airborne (drawn in front of every tube), positive z = behind (a giver Pal inside the arch).
    public readonly struct TravelRoute
    {
        // Samples of the arc-length table (the curve is split into this many equal parameter steps).
        public const int k_ArcSamples = 16;

        // Bisection steps that fit the control height so the curve's highest point is the apex.
        private const int k_PeakFitSteps = 14;

        // At height h the inner control points lift the middle of the curve to 0.75 h + 0.125 (y0 + y3).
        private const float k_MiddleControlShare = 0.75f;
        private const float k_MiddleEndShare = 0.125f;

        private readonly Vector3 m_Start;
        private readonly Vector3 m_End;
        private readonly float m_RiseTopY;
        private readonly float m_DropTopY;
        private readonly float m_ControlY;
        private readonly float m_ExitRim;
        private readonly float m_EnterRim;
        private readonly float[] m_Lengths;

        private TravelRoute(Vector3 start, Vector3 end, float riseTopY, float dropTopY, float controlY, float exitRim,
            float enterRim, float[] lengths)
        {
            m_Start = start;
            m_End = end;
            m_RiseTopY = riseTopY;
            m_DropTopY = dropTopY;
            m_ControlY = controlY;
            m_ExitRim = exitRim;
            m_EnterRim = enterRim;
            m_Lengths = lengths;
        }

        // A Pal re-commanded mid-flight starts in front of the tubes.
        public bool StartsAirborne => m_Start.z < 0f;

        // A giver Pal steps forward out of the arch: its depth eases to the end depth with the move.
        public bool StartsBehind => m_Start.z > 0f;

        // The arc flies between tubes; the straight motions stay at one tube.
        public bool IsArc => m_Lengths != null;

        // Path length in anchor units (the arc's sampled length; a straight route's distance).
        public float Length => IsArc ? RiseLength + m_Lengths[k_ArcSamples] + DropLength : Vector3.Distance(m_Start, m_End);

        // The straight climb out of the source and the straight drop into the target, on either side of the curve.
        private float RiseLength => m_RiseTopY - m_Start.y;
        private float DropLength => m_DropTopY - m_End.y;

        // The motion owns the whole position, depth included (lift, return, step-out, sink).
        public bool ControlsDepth => !IsArc;

        // A straight line from start to end.
        public static TravelRoute Straight(Vector3 start, Vector3 end)
        {
            return new TravelRoute(start, end, 0f, 0f, 0f, 0f, 0f, null);
        }

        // Straight up out of the source until the Pal clears its rim (mouthClearance above it), a round arc whose
        // highest point is apex, then straight down from the same height above the target's rim: the Pal never crosses
        // a tube wall sideways. Evaluated by arc length, so the speed along the path follows the tween's ease. The Pal is
        // airborne only above the rims (climb and first half of the curve: the exit rim; second half and drop: the
        // enter rim). Depth is left to the airborne flag.
        // lengths: a reusable buffer of k_ArcSamples + 1 floats (allocated when null or too short).
        // The arc's peak, lowered to the ceiling when it would rise above it, but never below the floor (clear of the rims).
        public static float ClampApex(float apex, float floor, float ceiling)
        {
            return Mathf.Max(floor, Mathf.Min(apex, ceiling));
        }

        public static TravelRoute Arc(Vector3 start, Vector3 end, float apex, float exitRim, float enterRim,
            float[] lengths = null, float mouthClearance = 0f)
        {
            if (lengths == null || lengths.Length < k_ArcSamples + 1)
            {
                lengths = new float[k_ArcSamples + 1];
            }

            float riseTopY = Mathf.Max(start.y, exitRim + mouthClearance);
            float dropTopY = Mathf.Max(end.y, enterRim + mouthClearance);
            float controlY = FitControlHeight(riseTopY, dropTopY, Mathf.Max(apex, Mathf.Max(riseTopY, dropTopY)));
            var route = new TravelRoute(start, end, riseTopY, dropTopY, controlY, exitRim, enterRim, lengths);
            route.FillLengths();
            return route;
        }

        // y(t) = y0 u^3 + 3 c u t + y3 t^3 (u = 1 - t) is a weighted mean of y0, c and y3, so at c = peak the curve stays
        // at or below the peak, and at the control height that lifts the middle to the peak it reaches it.
        private static float FitControlHeight(float startY, float endY, float peak)
        {
            float low = peak;
            float high = Mathf.Max(peak, (peak - k_MiddleEndShare * (startY + endY)) / k_MiddleControlShare);
            for (int step = 0; step < k_PeakFitSteps; step++)
            {
                float middle = 0.5f * (low + high);
                if (HighestY(startY, endY, middle) < peak)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            return high;
        }

        private static float HighestY(float startY, float endY, float controlY)
        {
            float highest = Mathf.Max(startY, endY);
            for (int sampleIndex = 1; sampleIndex < k_ArcSamples * 2; sampleIndex++)
            {
                float t = (float)sampleIndex / (k_ArcSamples * 2);
                float u = 1f - t;
                highest = Mathf.Max(highest, startY * u * u * u + 3f * controlY * u * t + endY * t * t * t);
            }

            return highest;
        }

        public Vector3 Evaluate(float progress, out bool inAir)
        {
            if (IsArc)
            {
                return EvaluateArc(progress, out inAir);
            }

            inAir = StartsAirborne;
            Vector3 position = Vector3.LerpUnclamped(m_Start, m_End, progress);
            if (!StartsBehind)
            {
                position.z = m_Start.z;
            }

            return position;
        }

        private Vector3 EvaluateArc(float progress, out bool inAir)
        {
            float distance = Mathf.Clamp01(progress) * Length;
            float rise = RiseLength;
            float curve = m_Lengths[k_ArcSamples];
            if (distance < rise)
            {
                float y = m_Start.y + distance;
                inAir = y > m_ExitRim;
                return new Vector3(m_Start.x, y, m_Start.z);
            }

            if (distance > rise + curve && DropLength > 0f)
            {
                float y = m_DropTopY - (distance - rise - curve);
                inAir = y > m_EnterRim;
                return new Vector3(m_End.x, Mathf.Max(y, m_End.y), m_Start.z);
            }

            float t = ParameterAt(distance - rise);
            Vector2 point = Bezier(t);
            inAir = point.y > (t <= 0.5f ? m_ExitRim : m_EnterRim);
            return new Vector3(point.x, point.y, m_Start.z);
        }

        // distance: along the curve only (the climb before it excluded).
        private float ParameterAt(float distance)
        {
            float total = m_Lengths[k_ArcSamples];
            if (total <= 0f)
            {
                return 0f;
            }

            for (int sampleIndex = 1; sampleIndex <= k_ArcSamples; sampleIndex++)
            {
                float upper = m_Lengths[sampleIndex];
                if (distance <= upper)
                {
                    float lower = m_Lengths[sampleIndex - 1];
                    float segment = upper - lower;
                    float within = segment > 0f ? (distance - lower) / segment : 0f;
                    return (sampleIndex - 1 + within) / k_ArcSamples;
                }
            }

            return 1f;
        }

        private void FillLengths()
        {
            m_Lengths[0] = 0f;
            Vector2 previous = Bezier(0f);
            for (int sampleIndex = 1; sampleIndex <= k_ArcSamples; sampleIndex++)
            {
                Vector2 point = Bezier((float)sampleIndex / k_ArcSamples);
                m_Lengths[sampleIndex] = m_Lengths[sampleIndex - 1] + Vector2.Distance(previous, point);
                previous = point;
            }
        }

        // P0 = (start.x, riseTop), P1 = (start.x, controlY), P2 = (end.x, controlY), P3 = (end.x, dropTop).
        private Vector2 Bezier(float t)
        {
            float u = 1f - t;
            float startWeight = u * u * u + 3f * u * u * t;
            float endWeight = 3f * u * t * t + t * t * t;
            float x = startWeight * m_Start.x + endWeight * m_End.x;
            float y = u * u * u * m_RiseTopY + 3f * u * t * m_ControlY + t * t * t * m_DropTopY;
            return new Vector2(x, y);
        }
    }
}
