using System;
using System.Collections.Generic;
using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Fx;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // Turns board commands into Pal sequences and owns the running ones (for fast-forward and kill-all).
    // Every command first interrupts the Pal's current motion, which reports anything it still owed the board.
    public sealed class PalMotionDirector
    {
        // A squashed Pal bulges sideways by half its vertical squash.
        private const float k_SquashSpread = 0.5f;
        private const int k_RevealPunchVibrato = 4;

        private readonly MotionConfig m_Motion;
        private readonly IPalMotionListener m_Listener;
        private readonly RevealMaterialPool m_RevealPool;
        private readonly IFlightCeiling m_Ceiling;
        private readonly List<PalMotion> m_Active;

        public PalMotionDirector(MotionConfig motion, IPalMotionListener listener, RevealMaterialPool revealPool,
            PalTrailPool trails, IFlightCeiling ceiling, int capacity)
        {
            m_Ceiling = ceiling ?? throw new ArgumentNullException(nameof(ceiling));
            m_Motion = motion ?? throw new ArgumentNullException(nameof(motion));
            m_Listener = listener ?? throw new ArgumentNullException(nameof(listener));
            m_RevealPool = revealPool ?? throw new ArgumentNullException(nameof(revealPool));
            Trails = trails ?? throw new ArgumentNullException(nameof(trails));
            m_Active = new List<PalMotion>(capacity);
        }

        // No Pal motion is running.
        public bool IsIdle => m_Active.Count == 0;

        internal PalTrailPool Trails { get; }

        internal float ArcFrontZ => m_Motion.ArcFrontZ;

        public void FastForwardAll()
        {
            float multiplier = m_Motion.FastForwardMultiplier;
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
                PalMotion motion = Interrupt(pals[slot]);
                motion.View.SetAirborne(false);
                Sequence sequence = Play(
                    motion,
                    TravelRoute.Straight(motion.View.transform.localPosition, tube.GetLiftLocalPosition(slot, m_Motion.SelectLift)),
                    new MotionSpec(orderIndex * m_Motion.StaggerDelay, m_Motion.LiftDuration, Ease.OutQuad));
                sequence.AppendCallback(motion.LiftArrivedCallback);
            }
        }

        public void Return(IReadOnlyList<PalView> pals, TubeView tube, int count)
        {
            int returnCount = Mathf.Min(count, pals.Count);
            for (int orderIndex = 0; orderIndex < returnCount; orderIndex++)
            {
                int slot = pals.Count - 1 - orderIndex;
                PalMotion motion = Interrupt(pals[slot]);
                motion.View.SetAirborne(false);
                Sequence sequence = Play(
                    motion,
                    TravelRoute.Straight(motion.View.transform.localPosition, tube.GetSlotLocalPosition(slot)),
                    new MotionSpec(orderIndex * m_Motion.StaggerDelay, m_Motion.ReturnDuration, Ease.InQuad));
                AppendLanding(sequence, motion);
                motion.ExpectSettled(tube.TubeId, tube.TubeId);
            }
        }

        // A giver Pal grows from behind the arch to its slot.
        public void StepOut(PalView pal, TubeView tube, int slot, int orderIndex)
        {
            PalMotion motion = Interrupt(pal);
            Vector3 baseScale = pal.BaseScale;
            pal.transform.localScale = baseScale * m_Motion.StepOutStartScale;
            Sequence sequence = Play(
                motion,
                TravelRoute.Straight(pal.transform.localPosition, tube.GetSlotLocalPosition(slot)),
                new MotionSpec(orderIndex * m_Motion.StaggerDelay, m_Motion.StepOutDuration, Ease.OutQuad));
            sequence.Join(pal.transform.DOScale(baseScale, m_Motion.StepOutDuration).SetEase(Ease.OutQuad));
            AppendLanding(sequence, motion);
            motion.ExpectSettled(tube.TubeId, tube.TubeId);
        }

        // Straight up out of the source, a round arc in front of every tube between, then straight down into the target
        // (never through a wall): the Pal swells toward the middle of the flight and shrinks back as it drops in.
        public void Travel(PalView pal, TubeView source, TubeView target, int slot, int orderIndex)
        {
            PalMotion motion = Interrupt(pal);
            pal.transform.SetParent(target.PalAnchor, true);
            Vector3 sourceRimWorld = source.PalAnchor.TransformPoint(new Vector3(0f, source.RimTopLocalY, 0f));
            float exitRim = target.PalAnchor.InverseTransformPoint(sourceRimWorld).y;
            float enterRim = target.RimTopLocalY;
            Vector3 start = pal.transform.localPosition;
            Vector3 end = target.GetSlotLocalPosition(slot);
            float mouth = m_Motion.ArcMouthClearance;
            float apex = Mathf.Max(exitRim, enterRim) + Mathf.Max(m_Motion.ArcRimClearance, mouth)
                + m_Motion.ArcHeightPerUnit * Mathf.Abs(end.x - start.x);
            // Keep the flight inside the play area, under the top HUD.
            float ceiling = target.PalAnchor.InverseTransformPoint(new Vector3(0f, m_Ceiling.WorldTopY, 0f)).y
                - m_Motion.ArcCeilingMargin;
            apex = TravelRoute.ClampApex(apex, Mathf.Max(exitRim, enterRim) + mouth, ceiling);
            float delay = orderIndex * m_Motion.StaggerDelay;
            TravelRoute route = TravelRoute.Arc(start, end, apex, exitRim, enterRim, motion.ArcLengths, mouth);

            // Speed-based: a far move takes longer than a near one, clamped so neither drags nor snaps.
            float duration = Mathf.Clamp(route.Length / m_Motion.TravelSpeed, m_Motion.TravelMinDuration, m_Motion.TravelMaxDuration);
            Sequence sequence = Play(motion, route, new MotionSpec(delay, duration, Ease.OutSine));
            JoinTravelSwell(sequence, pal, delay, duration);
            AppendLanding(sequence, motion);
            motion.ExpectSettled(source.TubeId, target.TubeId);
        }

        // Each Pal plays Sleep, sinks and dims; the last one reports the tube completed.
        public void Complete(IReadOnlyList<PalView> pals, int tubeId)
        {
            int count = pals.Count;
            if (count == 0)
            {
                m_Listener.OnTubeCompleted(tubeId);
                return;
            }

            var sunk = new Vector3(0f, -m_Motion.LockedSinkDepth, 0f);
            for (int orderIndex = 0; orderIndex < count; orderIndex++)
            {
                PalMotion motion = Interrupt(pals[orderIndex]);
                motion.View.SetAirborne(false);
                Vector3 start = motion.View.transform.localPosition;
                Sequence sequence = Play(
                    motion,
                    TravelRoute.Straight(start, start + sunk),
                    new MotionSpec(orderIndex * m_Motion.CompletionStagger, m_Motion.SinkDuration, Ease.OutQuad,
                        m_Motion.SleepLeadIn, motion.SleepStartCallback));
                sequence.AppendCallback(motion.SleepDoneCallback);
                if (orderIndex == count - 1)
                {
                    motion.ExpectCompleted(tubeId);
                }
            }
        }

        // A moving Pal only changes color; a resting one gets the question-mark wipe and a light scale punch
        // in place (no Animator state, so its pose and position stay as they are).
        public void Reveal(PalView pal, PalColor color)
        {
            PalMotion motion = GetMotion(pal);
            if (motion.Sequence != null)
            {
                pal.Apply(color, false);
                return;
            }

            Vector3 position = pal.transform.localPosition;
            Sequence sequence = DOTween.Sequence();
            motion.Begin(sequence, TravelRoute.Straight(position, position));
            m_Active.Add(motion);
            bool wiping = pal.PlayRevealWipe(color, m_Motion.RevealWipeDuration, m_RevealPool);
            float duration = wiping ? Mathf.Max(m_Motion.RevealDuration, m_Motion.RevealWipeDuration) : m_Motion.RevealDuration;
            if (m_Motion.RevealPunch > 0f && m_Motion.RevealDuration > 0f)
            {
                pal.ResetScale();
                sequence.Insert(0f, pal.transform.DOPunchScale(pal.BaseScale * m_Motion.RevealPunch, m_Motion.RevealDuration, k_RevealPunchVibrato, 0f));
            }

            sequence.InsertCallback(duration, motion.RevealDoneCallback);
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

        private PalMotion GetMotion(PalView pal)
        {
            if (pal.Motion == null)
            {
                pal.Motion = new PalMotion(pal, this, m_Listener);
            }

            return pal.Motion;
        }

        private PalMotion Interrupt(PalView pal)
        {
            PalMotion motion = GetMotion(pal);
            motion.Cancel();
            return motion;
        }

        private Sequence Play(PalMotion motion, TravelRoute route, in MotionSpec spec)
        {
            Sequence sequence = DOTween.Sequence();
            motion.Begin(sequence, route);
            m_Active.Add(motion);
            if (spec.Delay > 0f)
            {
                sequence.AppendInterval(spec.Delay);
            }

            if (spec.LeadInCallback != null)
            {
                sequence.AppendCallback(spec.LeadInCallback);
                sequence.AppendInterval(spec.LeadIn);
            }

            sequence.Append(DOTween.To(motion.ProgressGetter, motion.ProgressSetter, 1f, spec.Duration).SetEase(spec.Ease));
            return sequence;
        }

        private void JoinTravelSwell(Sequence sequence, PalView pal, float delay, float duration)
        {
            float peak = m_Motion.TravelPeakScale;
            if (peak <= 1f || duration <= 0f)
            {
                return;
            }

            Transform target = pal.transform;
            Vector3 baseScale = pal.BaseScale;
            float half = duration * 0.5f;
            sequence.Insert(delay, target.DOScale(baseScale * peak, half).SetEase(Ease.OutSine));
            sequence.Insert(delay + half, target.DOScale(baseScale, half).SetEase(Ease.InSine));
        }

        private void AppendLanding(Sequence sequence, PalMotion motion)
        {
            sequence.AppendCallback(motion.LandedCallback);
            float squash = m_Motion.LandSquash;
            if (squash > 0f)
            {
                Transform target = motion.View.transform;
                Vector3 baseScale = motion.View.BaseScale;
                float spread = 1f + squash * k_SquashSpread;
                var squashed = new Vector3(baseScale.x * spread, baseScale.y * (1f - squash), baseScale.z * spread);
                float half = m_Motion.LandSquashDuration;
                sequence.Append(target.DOScale(squashed, half).SetEase(Ease.OutQuad));
                sequence.Append(target.DOScale(baseScale, half).SetEase(Ease.InQuad));
            }

            sequence.AppendCallback(motion.SettledCallback);
        }
    }
}
