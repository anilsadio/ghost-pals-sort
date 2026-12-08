using System;
using DG.Tweening;
using VContainer.Unity;

namespace GhostPalsSort.Presentation.Fx
{
    /// <summary>Initializes DOTween with the pool sizes the board needs and kills every tween on shutdown.</summary>
    public sealed class TweenBootstrap : IInitializable, IDisposable
    {
        private const int k_TweenersCapacity = 500;
        private const int k_SequencesCapacity = 125;

        public void Initialize()
        {
            DOTween.Init(true, false, LogBehaviour.ErrorsOnly).SetCapacity(k_TweenersCapacity, k_SequencesCapacity);
        }

        public void Dispose()
        {
            DOTween.KillAll();
        }
    }
}
