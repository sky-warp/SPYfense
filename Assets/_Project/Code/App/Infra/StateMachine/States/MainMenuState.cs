using _Project.Code.App._Project.Code.App.Infra.SceneManagment;
using Cysharp.Threading.Tasks;

namespace _Project.Code.App._Project.Code.App.Infra.StateMachine.States
{
    public sealed class MainMenuState : IStateable
    {
        private readonly CustomSceneManager _sceneManager;

        public MainMenuState(CustomSceneManager sceneManager)
        {
            _sceneManager = sceneManager;
        }

        public async UniTask Enter()
        {
            await _sceneManager.LoadMainMenu();
        }

        public void Exit()
        {
        }
    }
}