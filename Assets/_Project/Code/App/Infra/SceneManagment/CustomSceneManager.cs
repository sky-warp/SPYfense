using _Project.Code.Data.SceneNames;
using UnityEngine.SceneManagement;

namespace _Project.Code.App.Infra.SceneManagment
{
    public class CustomSceneManager
    {
        private SceneNamesConfig _sceneNamesConfig;
        
        public CustomSceneManager(SceneNamesConfig sceneNamesConfig)
        {
            _sceneNamesConfig = sceneNamesConfig;
        }
        
        public void LoadMainMenu()
        {
            SceneManager.LoadScene(_sceneNamesConfig.MainMenuSceneName);
        }
    }
}