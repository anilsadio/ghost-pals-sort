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
        private readonly float m_ControlY;
        private readonly float m_ExitRim;
        private readonly float m_EnterRim;
        private readonly float[] m_Lengths;

        private TravelRoute(Vector3 start, Vector3 end, float controlY, float exitRim, float enterRim, float[] lengths)
        {
            m_Start = start;
            m_End = end;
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
        public float Length => IsArc ? m_Lengths[k_ArcSamples] : Vector3.Distance(m_Start, m_End);

        // The motion owns the whole position, depth included (lift, return, step-out, sink).
        public bool ControlsDepth => !IsArc;

        // A straight line from start to end.
        public static TravelRoute Straight(Vector3 start, Vector3 end)
        {
            return new TravelRoute(start, end, 0f, 0f, 0f, null);
        }

        // Straight up out of the source, a round arc whose highest point is apex, then straight down into the target. Evaluated by
        // arc length, so the speed along the curve follows the tween's ease. The Pal is airborne only above the rims
        // (first half: the exit rim, second half: the enter rim). Depth is left to the airborne flag.
        // lengths: a reusable buffer of k_ArcSamples + 1 floats (allocated when null or too short).
        public static TravelRoute Arc(Vector3 start, Vector3 end, float apex, float exitRim, float enterRim, float[] lengths = null)
        {
            if (lengths == null || lengths.Length < k_ArcSamples + 1)
            {
                lengths = new float[k_ArcSamples + 1];
            }

            float controlY = FitControlHeight(start.y, end.y, Mathf.Max(apex, Mathf.Max(start.y, end.y)));
            var route = new TravelRoute(start, end, controlY, exitRim, enterRim, lengths);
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
            float t = ParameterAt(Mathf.Clamp01(progress));
            Vector2 point = Bezier(t);
            inAir = point.y > (t <= 0.5f ? m_ExitRim : m_EnterRim);
            return new Vector3(point.x, point.y, m_Start.z);
        }

        private float ParameterAt(float progress)
        {
            float total = m_Lengths[k_ArcSamples];
            if (total <= 0f)
            {
                return progress;
            }

            float distance = progress * total;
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

        // P0 = start, P1 = (start.x, controlY), P2 = (end.x, controlY), P3 = end.
        private Vector2 Bezier(float t)
        {
            float u = 1f - t;
            float startWeight = u * u * u + 3f * u * u * t;
            float endWeight = 3f * u * t * t + t * t * t;
            float x = startWeight * m_Start.x + endWeight * m_End.x;
            float y = u * u * u * m_Start.y + 3f * u * t * m_ControlY + t * t * t * m_End.y;
            return new Vector2(x, y);
        }
    }
}
