using DG.Tweening;
using DG.Tweening.Core;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    internal sealed class PalMotion
    {
        private readonly PalMotionDirector m_Owner;
        private readonly DOGetter<float> m_GetProgress;
        private readonly DOSetter<float> m_SetProgress;
        private readonly TweenCallback m_OnLiftArrived;
        private readonly TweenCallback m_OnLanded;
        private readonly TweenCallback m_OnSettled;
        private readonly TweenCallback m_OnSleepStart;
        private readonly TweenCallback m_OnSleepDone;
        private readonly TweenCallback m_OnRevealDone;

        private Vector3 m_Start;
        private Vector3 m_End;
        private float m_Arc;
        private float m_Progress;
        private bool m_AirbornePending;
        private PendingKind m_Pending;

        public PalMotion(PalView view, PalMotionDirector owner)
        {
            View = view;
            m_Owner = owner;
            m_GetProgress = GetProgress;
            m_SetProgress = SetProgress;
            m_OnLiftArrived = OnLiftArrived;
            m_OnLanded = OnLanded;
            m_OnSettled = OnSettled;
            m_OnSleepStart = OnSleepStart;
            m_OnSleepDone = OnSleepDone;
            m_OnRevealDone = OnRevealDone;
        }

        private enum PendingKind
        {
            None,
            Settled,
            Completed
        }

        public PalView View { get; }
        public Sequence Sequence { get; private set; }
        public int SourceTube { get; set; }
        public int TargetTube { get; set; }

        public DOGetter<float> ProgressGetter => m_GetProgress;
        public DOSetter<float> ProgressSetter => m_SetProgress;
        public TweenCallback LiftArrivedCallback => m_OnLiftArrived;
        public TweenCallback LandedCallback => m_OnLanded;
        public TweenCallback SettledCallback => m_OnSettled;
        public TweenCallback SleepStartCallback => m_OnSleepStart;
        public TweenCallback SleepDoneCallback => m_OnSleepDone;
        public TweenCallback RevealDoneCallback => m_OnRevealDone;

        public void Begin(Sequence sequence, Vector3 start, Vector3 end, float arc)
        {
            Sequence = sequence;
            m_Start = start;
            m_End = end;
            m_Arc = arc;
            m_Progress = 0f;
            m_AirbornePending = false;
        }

        // The Pal leaves the ground when it actually starts moving, not during its stagger delay.
        public void RequestAirborne()
        {
            m_AirbornePending = true;
        }

        public void ExpectSettled()
        {
            m_Pending = PendingKind.Settled;
        }

        public void ExpectCompleted()
        {
            m_Pending = PendingKind.Completed;
        }

        public void KillSilently()
        {
            m_Pending = PendingKind.None;
            if (Sequence == null)
            {
                return;
            }

            Sequence.Kill();
            Sequence = null;
            m_Owner.Remove(this);
        }

        public void Cancel()
        {
            PendingKind pending = m_Pending;
            m_Pending = PendingKind.None;
            if (Sequence != null)
            {
                Sequence.Kill();
                Sequence = null;
                m_Owner.Remove(this);
                View.ResetScale();
            }

            RaisePending(pending);
        }

        private float GetProgress()
        {
            return m_Progress;
        }

        private void SetProgress(float progress)
        {
            m_Progress = progress;
            if (m_AirbornePending)
            {
                m_AirbornePending = false;
                View.SetAirborne(true);
                m_Start.z = View.transform.localPosition.z;
            }

            Vector3 position = Vector3.LerpUnclamped(m_Start, m_End, progress);
            position.y += m_Arc * 4f * progress * (1f - progress);
            position.z = m_Start.z;
            View.transform.localPosition = position;
        }

        private void EndSequence()
        {
            Sequence = null;
            m_Owner.Remove(this);
        }

        private void OnLiftArrived()
        {
            EndSequence();
            View.SetSelected(true);
            View.PlayState(PalVisualState.Hover);
        }

        private void OnLanded()
        {
            View.SetAirborne(false);
            View.SetSelected(false);
            View.PlayState(PalVisualState.Land);
            m_Owner.NotifyLanded(TargetTube);
        }

        private void OnSettled()
        {
            EndSequence();
            View.ResetScale();
            View.PlayState(PalVisualState.Idle);
            PendingKind pending = m_Pending;
            m_Pending = PendingKind.None;
            RaisePending(pending);
        }

        private void OnSleepStart()
        {
            View.SetSelected(false);
            View.PlayState(PalVisualState.Sleep);
        }

        private void OnSleepDone()
        {
            EndSequence();
            View.SetDimmed(true);
            View.PlayState(PalVisualState.SleepIdle);
            PendingKind pending = m_Pending;
            m_Pending = PendingKind.None;
            RaisePending(pending);
        }

        private void OnRevealDone()
        {
            EndSequence();
            View.PlayState(PalVisualState.Idle);
        }

        private void RaisePending(PendingKind pending)
        {
            switch (pending)
            {
                case PendingKind.Settled:
                    m_Owner.NotifySettled(SourceTube, TargetTube);
                    break;
                case PendingKind.Completed:
                    m_Owner.NotifyCompleted(TargetTube);
                    break;
            }
        }
    }
}
