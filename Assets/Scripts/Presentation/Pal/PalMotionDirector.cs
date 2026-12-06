using System;
using System.Collections.Generic;
using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    public sealed class PalMotionDirector
    {
        private const float k_SquashDuration = 0.07f;
        private const float k_SleepLeadIn = 0.3f;
        private const float k_SinkDuration = 0.25f;
        private const float k_ArcHeightPerDistance = 0.4f;

        private readonly GameFeelConfig m_Feel;
        private readonly IPalMotionListener m_Listener;
        private readonly List<PalMotion> m_Active;

        public PalMotionDirector(GameFeelConfig feel, PalCatalog catalog, IPalMotionListener listener, int capacity)
        {
            m_Feel = feel ?? throw new ArgumentNullException(nameof(feel));
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            m_Listener = listener ?? throw new ArgumentNullException(nameof(listener));
            m_Active = new List<PalMotion>(capacity);
        }

        public PalCatalog Catalog { get; }

        public int ActiveCount => m_Active.Count;

        public void FastForwardAll()
        {
            float multiplier = m_Feel.FastForwardMultiplier;
            for (int motionIndex = 0; motionIndex < m_Active.Count; motionIndex++)
            {
                Sequence sequence = m_Active[motionIndex].Sequence;
                if (sequence != null)
                {
                    sequence.timeScale = multiplier;
                }
            }
        }

        public void KillAll()
        {
            for (int motionIndex = m_Active.Count - 1; motionIndex >= 0; motionIndex--)
            {
                m_Active[motionIndex].KillSilently();
            }

            m_Active.Clear();
        }

        public void Lift(IReadOnlyList<PalView> pals, TubeView tube, int count)
        {
            int liftCount = Mathf.Min(count, pals.Count);
            for (int orderIndex = 0; orderIndex < liftCount; orderIndex++)
            {
                int slot = pals.Count - 1 - orderIndex;
                PalView pal = pals[slot];
                pal.SetAirborne(false);
                PalMotion motion = GetMotion(pal);
                Sequence sequence = Begin(
                    motion,
                    orderIndex * m_Feel.StaggerDelay,
                    tube.GetLiftLocalPosition(slot, m_Feel.SelectLift),
                    0f,
                    m_Feel.LiftDuration,
                    Ease.OutQuad);
                sequence.AppendCallback(motion.LiftArrivedCallback);
            }
        }

        public void Return(IReadOnlyList<PalView> pals, TubeView tube, int count)
        {
            int returnCount = Mathf.Min(count, pals.Count);
            for (int orderIndex = 0; orderIndex < returnCount; orderIndex++)
            {
                int slot = pals.Count - 1 - orderIndex;
                pals[slot].SetAirborne(false);
                PalMotion motion = GetMotion(pals[slot]);
                Sequence sequence = Begin(
                    motion,
                    orderIndex * m_Feel.StaggerDelay,
                    tube.GetSlotLocalPosition(slot),
                    0f,
                    m_Feel.ReturnDuration,
                    Ease.InQuad);
                motion.SourceTube = tube.TubeId;
                motion.TargetTube = tube.TubeId;
                AppendLanding(sequence, motion);
                motion.ExpectSettled();
            }
        }

        // Up out of the source, an arc over to just above the target, then straight down into it. The arc rises
        // ArcHeight above the higher rim, but never more than k_ArcHeightPerDistance of the horizontal distance, so a
        // hop to the next tube stays low.
        public void Travel(PalView pal, TubeView source, TubeView target, int slot, int orderIndex)
        {
            PalMotion motion = GetMotion(pal);
            motion.Cancel();
            pal.transform.SetParent(target.PalAnchor, true);
            Vector3 sourceRimWorld = source.PalAnchor.TransformPoint(new Vector3(0f, source.RimTopLocalY, 0f));
            float exitRim = target.PalAnchor.InverseTransformPoint(sourceRimWorld).y;
            float enterRim = target.RimTopLocalY;
            Vector3 start = pal.transform.localPosition;
            Vector3 end = target.GetSlotLocalPosition(slot);
            float exitTop = exitRim + m_Feel.TravelClearance;
            float enterTop = enterRim + m_Feel.TravelClearance;
            float arcHeight = Mathf.Min(m_Feel.ArcHeight, Mathf.Abs(end.x - start.x) * k_ArcHeightPerDistance);
            float arcPeak = Mathf.Max(Mathf.Max(start.y, exitTop), enterTop) + arcHeight;
            Sequence sequence = Begin(
                motion,
                orderIndex * m_Feel.StaggerDelay,
                end,
                0f,
                m_Feel.TravelDuration,
                Ease.InOutSine);
            motion.SetRoute(exitTop, enterTop, arcPeak, exitRim, enterRim);
            motion.SourceTube = source.TubeId;
            motion.TargetTube = target.TubeId;
            AppendLanding(sequence, motion);
            motion.ExpectSettled();
        }

        public void Complete(IReadOnlyList<PalView> pals, int tubeId)
        {
            int count = pals.Count;
            if (count == 0)
            {
                m_Listener.OnTubeCompleted(tubeId);
                return;
            }

            for (int orderIndex = 0; orderIndex < count; orderIndex++)
            {
                pals[orderIndex].SetAirborne(false);
                PalMotion motion = GetMotion(pals[orderIndex]);
                Vector3 sunk = new Vector3(0f, -m_Feel.LockedSinkDepth, 0f);
                Sequence sequence = Begin(
                    motion,
                    orderIndex * m_Feel.CompletionStagger,
                    motion.View.transform.localPosition + sunk,
                    0f,
                    k_SinkDuration,
                    Ease.OutQuad,
                    k_SleepLeadIn,
                    motion.SleepStartCallback);
                sequence.AppendCallback(motion.SleepDoneCallback);
                motion.TargetTube = tubeId;
                if (orderIndex == count - 1)
                {
                    motion.ExpectCompleted();
                }
            }
        }

        public void Reveal(PalView pal, PalColor color)
        {
            PalMotion motion = GetMotion(pal);
            if (motion.Sequence != null)
            {
                pal.Apply(color, false, Catalog);
                return;
            }

            Vector3 position = pal.transform.localPosition;
            Sequence sequence = DOTween.Sequence();
            motion.Begin(sequence, position, position, 0f);
            pal.Apply(color, false, Catalog);
            pal.PlayState(PalVisualState.Reveal);
            m_Active.Add(motion);
            sequence.AppendInterval(m_Feel.RevealDuration);
            sequence.AppendCallback(motion.RevealDoneCallback);
        }

        internal void Remove(PalMotion motion)
        {
            int index = m_Active.IndexOf(motion);
            if (index < 0)
            {
                return;
            }

            int last = m_Active.Count - 1;
            m_Active[index] = m_Active[last];
            m_Active.RemoveAt(last);
        }

        internal void NotifyLanded(int tubeId)
        {
            m_Listener.OnPalLanded(tubeId);
        }

        internal void NotifySettled(int sourceTube, int targetTube)
        {
            m_Listener.OnPalSettled(sourceTube, targetTube);
        }

        internal void NotifyCompleted(int tubeId)
        {
            m_Listener.OnTubeCompleted(tubeId);
        }

        private PalMotion GetMotion(PalView pal)
        {
            if (pal.Motion == null)
            {
                pal.Motion = new PalMotion(pal, this);
            }

            return pal.Motion;
        }

        private Sequence Begin(
            PalMotion motion,
            float delay,
            Vector3 end,
            float arc,
            float duration,
            Ease ease,
            float leadIn = 0f,
            TweenCallback leadInCallback = null)
        {
            motion.Cancel();
            Sequence sequence = DOTween.Sequence();
            motion.Begin(sequence, motion.View.transform.localPosition, end, arc);
            m_Active.Add(motion);
            if (delay > 0f)
            {
                sequence.AppendInterval(delay);
            }

            if (leadInCallback != null)
            {
                sequence.AppendCallback(leadInCallback);
                sequence.AppendInterval(leadIn);
            }

            sequence.Append(DOTween.To(motion.ProgressGetter, motion.ProgressSetter, 1f, duration).SetEase(ease));
            return sequence;
        }

        private void AppendLanding(Sequence sequence, PalMotion motion)
        {
            sequence.AppendCallback(motion.LandedCallback);
            float squash = m_Feel.LandSquash;
            if (squash > 0f)
            {
                Transform target = motion.View.transform;
                Vector3 baseScale = motion.View.BaseScale;
                var squashed = new Vector3(baseScale.x * (1f + squash * 0.5f), baseScale.y * (1f - squash), baseScale.z * (1f + squash * 0.5f));
                sequence.Append(target.DOScale(squashed, k_SquashDuration).SetEase(Ease.OutQuad));
                sequence.Append(target.DOScale(baseScale, k_SquashDuration).SetEase(Ease.InQuad));
            }

            sequence.AppendCallback(motion.SettledCallback);
        }
    }
}
