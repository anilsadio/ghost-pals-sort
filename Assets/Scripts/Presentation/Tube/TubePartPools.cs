using System;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // The optional tube parts, one pool each. A tube takes only the parts its kind and obstacles need and gives them
    // back when it despawns.
    public sealed class TubePartPools : IDisposable
    {
        private const int k_CoverPrewarm = 4;
        private const int k_GiverPrewarm = 4;
        private const int k_LabelPrewarm = 6;
        private const int k_CapPrewarm = BoardLayout.k_MaxTubes;
        private const int k_BadgePrewarm = 4;
        private const int k_MaxPerPart = BoardLayout.k_MaxTubes;

        private readonly ComponentPool<CoverVisual> m_Covers;
        private readonly ComponentPool<GiverVisual> m_Givers;
        private readonly ComponentPool<ColorLabelVisual> m_Labels;
        private readonly ComponentPool<TubeCapVisual> m_Caps;
        private readonly ComponentPool<ReserveBadgeVisual> m_Badges;

        public TubePartPools(CoverVisual coverPrefab, GiverVisual giverPrefab, ColorLabelVisual labelPrefab,
            TubeCapVisual capPrefab, ReserveBadgeVisual badgePrefab, Transform parent)
        {
            m_Covers = new ComponentPool<CoverVisual>(coverPrefab, parent, k_CoverPrewarm, k_MaxPerPart);
            m_Givers = new ComponentPool<GiverVisual>(giverPrefab, parent, k_GiverPrewarm, k_MaxPerPart);
            m_Labels = new ComponentPool<ColorLabelVisual>(labelPrefab, parent, k_LabelPrewarm, k_MaxPerPart);
            m_Caps = new ComponentPool<TubeCapVisual>(capPrefab, parent, k_CapPrewarm, k_MaxPerPart);
            m_Badges = new ComponentPool<ReserveBadgeVisual>(badgePrefab, parent, k_BadgePrewarm, k_MaxPerPart);
        }

        public int ActiveCovers => m_Covers.CountActive;
        public int ActiveGivers => m_Givers.CountActive;
        public int ActiveLabels => m_Labels.CountActive;
        public int ActiveCaps => m_Caps.CountActive;
        public int ActiveBadges => m_Badges.CountActive;

        public CoverVisual GetCover()
        {
            return m_Covers.Get();
        }

        public GiverVisual GetGiver()
        {
            return m_Givers.Get();
        }

        public ColorLabelVisual GetLabel()
        {
            return m_Labels.Get();
        }

        public TubeCapVisual GetCap()
        {
            return m_Caps.Get();
        }

        public ReserveBadgeVisual GetBadge()
        {
            return m_Badges.Get();
        }

        public void Release(CoverVisual cover)
        {
            m_Covers.Release(cover);
        }

        public void Release(GiverVisual giver)
        {
            m_Givers.Release(giver);
        }

        public void Release(ColorLabelVisual label)
        {
            m_Labels.Release(label);
        }

        public void Release(TubeCapVisual cap)
        {
            m_Caps.Release(cap);
        }

        public void Release(ReserveBadgeVisual badge)
        {
            m_Badges.Release(badge);
        }

        public void Dispose()
        {
            m_Covers.Dispose();
            m_Givers.Dispose();
            m_Labels.Dispose();
            m_Caps.Dispose();
            m_Badges.Dispose();
        }
    }
}
