using System.Threading;
using Cysharp.Threading.Tasks;
using GhostPalsSort.App.Services;
using GhostPalsSort.Presentation.Ui;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    public sealed class BootLoader : IAsyncStartable
    {
        private const string k_GameSceneName = "Game";

        private readonly LoadingScreenView m_LoadingScreen;

        public BootLoader(LoadingScreenView loadingScreen)
        {
            m_LoadingScreen = loadingScreen;
        }

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            DisplayFrameRate.Apply();
            Scene gameScene = SceneManager.GetSceneByName(k_GameSceneName);
            if (!gameScene.isLoaded)
            {
                await SceneManager.LoadSceneAsync(k_GameSceneName, LoadSceneMode.Additive).ToUniTask(cancellationToken: cancellation);
                gameScene = SceneManager.GetSceneByName(k_GameSceneName);
            }

            SceneManager.SetActiveScene(gameScene);

            // The Game scope starts its first level on the frame after the scene loads; hide once it is on screen.
            await UniTask.NextFrame(cancellation);
            m_LoadingScreen.Hide();
        }
    }
}
