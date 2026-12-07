using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    public sealed class BootLoader : IAsyncStartable
    {
        private const string k_GameSceneName = "Game";

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            Scene gameScene = SceneManager.GetSceneByName(k_GameSceneName);
            if (!gameScene.isLoaded)
            {
                await SceneManager.LoadSceneAsync(k_GameSceneName, LoadSceneMode.Additive).ToUniTask(cancellationToken: cancellation);
                gameScene = SceneManager.GetSceneByName(k_GameSceneName);
            }

            SceneManager.SetActiveScene(gameScene);
        }
    }
}
