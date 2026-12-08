using DG.Tweening;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Fx
{
    // A pooled dust trail: a world-space particle system that rides a flying Pal, then stops emitting and lingers
    // until its last puffs fade before it returns to its pool.
    public sealed class PalTrailFx : MonoBehaviour, IPoolable
    {
        [SerializeField] private ParticleSystem m_Particles;

        private PalTrailPool m_Owner;
        private TweenCallback m_LingerDone;
        private Tween m_Linger;

        private ParticleSystem Particles
        {
            get
            {
                if (m_Particles == null)
                {
                    m_Particles = GetComponent<ParticleSystem>();
                }

                return m_Particles;
            }
        }

        private void OnDestroy()
        {
            KillLinger();
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            KillLinger();
            if (Particles != null)
            {
                Particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // Rides the target at its pivot and starts emitting (emission is by distance, so it only puffs while moving).
        public void Follow(PalTrailPool owner, Transform target)
        {
            m_Owner = owner;
            KillLinger();
            Transform self = transform;
            self.SetParent(target, false);
            self.localPosition = Vector3.zero;
            if (Particles != null)
            {
                Particles.Play(true);
            }
        }

        // Stops emitting where it is and returns to the pool after the given seconds (at once when zero).
        public void Linger(Transform root, float seconds)
        {
            if (Particles != null)
            {
                Particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            transform.SetParent(root, true);
            if (seconds <= 0f)
            {
                OnLingerDone();
                return;
            }

            if (m_LingerDone == null)
            {
                m_LingerDone = OnLingerDone;
            }

            KillLinger();
            m_Linger = DOVirtual.DelayedCall(seconds, m_LingerDone, false);
        }

        private void KillLinger()
        {
            if (m_Linger == null)
            {
                return;
            }

            m_Linger.Kill();
            m_Linger = null;
        }

        private void OnLingerDone()
        {
            m_Linger = null;
            if (m_Owner != null)
            {
                m_Owner.Release(this);
            }
        }
    }
}
