using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // Where a Pal is at a given progress (0..1) of one motion, in its tube anchor's local space. Board-local depth:
    // negative z = airborne (drawn in front of every tube), positive z = behind (a giver Pal inside the arch).
    public readonly struct TravelRoute
    {
        private readonly Vector3 m_Start;
        private readonly Vector3 m_End;
        private readonly float m_Cruise;
        private readonly float m_ExitRim;
        private readonly float m_EnterRim;
        private readonly bool m_OverRims;

        private TravelRoute(Vector3 start, Vector3 end, bool overRims, float cruise, float exitRim, float enterRim)
        {
            m_Start = start;
            m_End = end;
            m_OverRims = overRims;
            m_Cruise = cruise;
            m_ExitRim = exitRim;
            m_EnterRim = enterRim;
        }

        // A Pal re-commanded mid-flight starts in front of the tubes.
        public bool StartsAirborne => m_Start.z < 0f;

        // A giver Pal steps forward out of the arch: its depth eases to the end depth with the move.
        public bool StartsBehind => m_Start.z > 0f;

        // The motion owns the whole position, depth included (lift, return, step-out, sink).
        public bool ControlsDepth => !m_OverRims;

        // A straight line from start to end.
        public static TravelRoute Straight(Vector3 start, Vector3 end)
        {
            return new TravelRoute(start, end, false, 0f, 0f, 0f);
        }

        // Rise to the cruise height, cross, then drop into the target. The Pal is airborne only above the rims, so it
        // stays inside both tubes while rising and dropping. Depth is left to the airborne flag.
        public static TravelRoute OverRims(Vector3 start, Vector3 end, float cruise, float exitRim, float enterRim)
        {
            return new TravelRoute(start, end, true, cruise, exitRim, enterRim);
        }

        public Vector3 Evaluate(float progress, out bool inAir)
        {
            if (m_OverRims)
            {
                return EvaluateOverRims(progress, out inAir);
            }

            inAir = StartsAirborne;
            Vector3 position = Vector3.LerpUnclamped(m_Start, m_End, progress);
            if (!StartsBehind)
            {
                position.z = m_Start.z;
            }

            return position;
        }

        private Vector3 EvaluateOverRims(float progress, out bool inAir)
        {
            float rise = Mathf.Abs(m_Cruise - m_Start.y);
            float cross = Mathf.Abs(m_End.x - m_Start.x);
            float drop = Mathf.Abs(m_Cruise - m_End.y);
            float total = rise + cross + drop;
            float distance = Mathf.Clamp01(progress) * total;

            if (total <= 0f || distance <= rise)
            {
                float y = Mathf.Lerp(m_Start.y, m_Cruise, rise > 0f ? distance / rise : 1f);
                inAir = y > m_ExitRim;
                return new Vector3(m_Start.x, y, m_Start.z);
            }

            if (distance <= rise + cross)
            {
                inAir = true;
                return new Vector3(Mathf.Lerp(m_Start.x, m_End.x, cross > 0f ? (distance - rise) / cross : 1f), m_Cruise, m_Start.z);
            }

            float dropY = Mathf.Lerp(m_Cruise, m_End.y, drop > 0f ? (distance - rise - cross) / drop : 1f);
            inAir = dropY > m_EnterRim;
            return new Vector3(m_End.x, dropY, m_Start.z);
        }
    }
}
