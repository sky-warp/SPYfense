using _Project.Code.Data.SceneNames;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace _Project.Code.App.Infra.SceneManagment
{
    public sealed class CustomSceneManager
    {
        private readonly SceneNamesConfig _sceneNamesConfig;

        public CustomSceneManager(SceneNamesConfig sceneNamesConfig)
        {
            _sceneNamesConfig = sceneNamesConfig;
        }

        public async UniTask LoadMainMenu()
        {
            await SceneManager.LoadSceneAsync(_sceneNamesConfig.MainMenuSceneName).ToUniTask();
        }

        public async UniTask LoadLevel()
        {
            await SceneManager.LoadSceneAsync(_sceneNamesConfig.LevelSceneName).ToUniTask();
        }
    }
}