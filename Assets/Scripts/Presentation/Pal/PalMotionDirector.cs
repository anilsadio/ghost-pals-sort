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
        private const float k_StepOutStartScale = 0.6f;

        private readonly GameFeelConfig m_Feel;
        private readonly IPalMotionListener m_Listener;
        private readonly List<PalMotion> m_Active;
        private RevealMaterialPool m_RevealPool;
        private Action<Material> m_ReturnClone;

        public PalMotionDirector(GameFeelConfig feel, PalCatalog catalog, IPalMotionListener listener, int capacity)
        {
            m_Feel = feel ?? throw new ArgumentNullException(nameof(feel));
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            m_Listener = listener ?? throw new ArgumentNullException(nameof(listener));
            m_Active = new List<PalMotion>(capacity);
        }

        public PalCatalog Catalog { get; }

        public RevealMaterialPool RevealPool
        {
            get => m_RevealPool;
            set
            {
                m_RevealPool = value;
                m_ReturnClone = value != null ? value.Return : null;
            }
        }

        public int ActiveCount => m_Active.Count;

        public void FastForwardAll()
        {
            float multiplier = m_Feel.FastForwardMultiplier;
            for (int motionIndex = 0; motionIndex < m_Active.Count; motionIndex++)
            {
                PalMotion motion = m_Active[motionIndex];
                Sequence sequence = motion.Sequence;
                if (sequence != null)
                {
                    sequence.timeScale = multiplier;
                }

                motion.View.FastForwardWipe(multiplier);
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

        public void StepOut(PalView pal, TubeView tube, int slot, int orderIndex)
        {
            PalMotion motion = GetMotion(pal);
            Vector3 baseScale = pal.BaseScale;
            pal.transform.localScale = baseScale * k_StepOutStartScale;
            Sequence sequence = Begin(
                motion,
                orderIndex * m_Feel.StaggerDelay,
                tube.GetSlotLocalPosition(slot),
                0f,
                m_Feel.TravelDuration,
                Ease.OutQuad);
            sequence.Join(pal.transform.DOScale(baseScale, m_Feel.TravelDuration).SetEase(Ease.OutQuad));
            motion.SourceTube = tube.TubeId;
            motion.TargetTube = tube.TubeId;
            AppendLanding(sequence, motion);
            motion.ExpectSettled();
        }

        // Up out of the source, across above both rims, then straight down into the target (v1.2).
        public void Travel(PalView pal, TubeView source, TubeView target, int slot, int orderIndex)
        {
            PalMotion motion = GetMotion(pal);
            motion.Cancel();
            pal.transform.SetParent(target.PalAnchor, true);
            Vector3 sourceRimWorld = source.PalAnchor.TransformPoint(new Vector3(0f, source.RimTopLocalY, 0f));
            float exitRim = target.PalAnchor.InverseTransformPoint(sourceRimWorld).y;
            float enterRim = target.RimTopLocalY;
            Vector3 start = pal.transform.localPosition;
            float cruise = Mathf.Max(start.y, Mathf.Max(exitRim, enterRim) + m_Feel.TravelClearance);
            Sequence sequence = Begin(
                motion,
                orderIndex * m_Feel.StaggerDelay,
                target.GetSlotLocalPosition(slot),
                0f,
                m_Feel.TravelDuration,
                Ease.InOutSine);
            motion.SetRoute(cruise, exitRim, enterRim);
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
            float duration = m_Feel.RevealDuration;
            if (!TryWipe(pal, color))
            {
                pal.Apply(color, false, Catalog);
            }
            else
            {
                duration = Mathf.Max(duration, m_Feel.RevealWipeDuration);
            }

            pal.PlayState(PalVisualState.Reveal);
            m_Active.Add(motion);
            sequence.AppendInterval(duration);
            sequence.AppendCallback(motion.RevealDoneCallback);
        }

        private bool TryWipe(PalView pal, PalColor color)
        {
            if (m_RevealPool == null || !Catalog.TryGet(color, out PalCatalog.ColorVisual visual)
                || !m_RevealPool.TryRent(out Material clone))
            {
                return false;
            }

            if (pal.PlayRevealWipe(color, clone, visual.DisplayTint, m_Feel.RevealWipeDuration, m_ReturnClone))
            {
                return true;
            }

            m_RevealPool.Return(clone);
            return false;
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
