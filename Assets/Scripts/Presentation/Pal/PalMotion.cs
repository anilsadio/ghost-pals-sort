using DG.Tweening;
using DG.Tweening.Core;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The running sequence of one Pal and what it owes the board when it ends (a settle or a tube completion).
    // Callbacks are cached delegates, created once per Pal.
    internal sealed class PalMotion
    {
        private readonly PalMotionDirector m_Owner;
        private readonly IPalMotionListener m_Listener;
        private readonly DOGetter<float> m_GetProgress;
        private readonly DOSetter<float> m_SetProgress;

        private TravelRoute m_Route;
        private float m_Progress;
        private bool m_InAir;
        private PendingKind m_Pending;

        public PalMotion(PalView view, PalMotionDirector owner, IPalMotionListener listener)
        {
            View = view;
            m_Owner = owner;
            m_Listener = listener;
            m_GetProgress = GetProgress;
            m_SetProgress = SetProgress;
            LiftArrivedCallback = OnLiftArrived;
            LandedCallback = OnLanded;
            SettledCallback = OnSettled;
            SleepStartCallback = OnSleepStart;
            SleepDoneCallback = OnSleepDone;
            RevealDoneCallback = OnRevealDone;
        }

        private enum PendingKind
        {
            None,
            Settled,
            Completed
        }

        public PalView View { get; }
        public Sequence Sequence { get; private set; }
        public int SourceTube { get; private set; }
        public int TargetTube { get; private set; }

        public DOGetter<float> ProgressGetter => m_GetProgress;
        public DOSetter<float> ProgressSetter => m_SetProgress;
        public TweenCallback LiftArrivedCallback { get; }
        public TweenCallback LandedCallback { get; }
        public TweenCallback SettledCallback { get; }
        public TweenCallback SleepStartCallback { get; }
        public TweenCallback SleepDoneCallback { get; }
        public TweenCallback RevealDoneCallback { get; }

        public void Begin(Sequence sequence, TravelRoute route)
        {
            Sequence = sequence;
            m_Route = route;
            m_Progress = 0f;
            m_InAir = route.StartsAirborne;
        }

        public void ExpectSettled(int sourceTube, int targetTube)
        {
            SourceTube = sourceTube;
            TargetTube = targetTube;
            m_Pending = PendingKind.Settled;
        }

        public void ExpectCompleted(int tubeId)
        {
            TargetTube = tubeId;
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

        // Stops the running sequence; whatever it owed the board is reported now.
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
            Vector3 position = m_Route.Evaluate(progress, out bool inAir);
            Transform target = View.transform;
            if (!m_Route.ControlsDepth)
            {
                position.z = target.localPosition.z;
            }

            target.localPosition = position;
            if (inAir != m_InAir)
            {
                m_InAir = inAir;
                View.SetAirborne(inAir);
            }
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
            m_Listener.OnPalLanded(TargetTube);
        }

        private void OnSettled()
        {
            EndSequence();
            View.ResetScale();
            View.PlayState(PalVisualState.Idle);
            RaiseAndClearPending();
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
            RaiseAndClearPending();
        }

        private void OnRevealDone()
        {
            EndSequence();
            View.PlayState(PalVisualState.Idle);
        }

        private void RaiseAndClearPending()
        {
            PendingKind pending = m_Pending;
            m_Pending = PendingKind.None;
            RaisePending(pending);
        }

        private void RaisePending(PendingKind pending)
        {
            switch (pending)
            {
                case PendingKind.Settled:
                    m_Listener.OnPalSettled(SourceTube, TargetTube);
                    break;
                case PendingKind.Completed:
                    m_Listener.OnTubeCompleted(TargetTube);
                    break;
            }
        }
    }
}
