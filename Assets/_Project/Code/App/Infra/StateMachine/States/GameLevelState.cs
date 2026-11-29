using _Project.Code.App.Infra.SceneManagment;
using Cysharp.Threading.Tasks;

namespace _Project.Code.App.Infra.StateMachine.States
{
    public sealed class GameLevelState : IStateable
    {
        private readonly CustomSceneManager _sceneManager;

        public GameLevelState(CustomSceneManager sceneManager)
        {
            _sceneManager = sceneManager;
        }

        public async UniTask Enter()
        {
            await _sceneManager.LoadLevel();
        }

        public void Exit()
        {
        }
    }
}
