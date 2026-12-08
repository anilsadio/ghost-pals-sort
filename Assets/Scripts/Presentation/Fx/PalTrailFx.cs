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
            self.localRotation = Quaternion.identity;
            self.localScale = Vector3.one;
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

            // Keep the world position, but never bake the Pal's scale into the trail: particles scale with the
            // trail's own transform (Local scaling), so a baked scale would blow the next flight's puffs up.
            Transform self = transform;
            self.SetParent(root, true);
            self.localRotation = Quaternion.identity;
            self.localScale = Vector3.one;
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
