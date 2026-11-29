using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    public sealed class BootLoader : IAsyncStartable, IDisposable
    {
        private const string k_GameSceneName = "Game";
        private const int k_TweenersCapacity = 400;
        private const int k_SequencesCapacity = 100;

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            DOTween.Init(true, false, LogBehaviour.ErrorsOnly).SetCapacity(k_TweenersCapacity, k_SequencesCapacity);

            Scene gameScene = SceneManager.GetSceneByName(k_GameSceneName);
            if (!gameScene.isLoaded)
            {
                await SceneManager.LoadSceneAsync(k_GameSceneName, LoadSceneMode.Additive).ToUniTask(cancellationToken: cancellation);
                gameScene = SceneManager.GetSceneByName(k_GameSceneName);
            }

            SceneManager.SetActiveScene(gameScene);
        }

        public void Dispose()
        {
            DOTween.KillAll();
        }
    }
}
