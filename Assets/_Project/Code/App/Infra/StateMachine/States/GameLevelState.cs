using System;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Infra.SceneManagment;
using Cysharp.Threading.Tasks;
using MessagePipe;

namespace _Project.Code.App.Infra.StateMachine.States
{
    public sealed class GameLevelState : IStateable
    {
        private readonly CustomSceneManager _sceneManager;
        private readonly GameStateMachine _stateMachine;
        private readonly ISubscriber<RestartLevelMessage> _restartLevelSubscriber;

        private IDisposable _restartLevelSubscription;

        public GameLevelState(
            CustomSceneManager sceneManager,
            GameStateMachine stateMachine,
            ISubscriber<RestartLevelMessage> restartLevelSubscriber)
        {
            _sceneManager = sceneManager;
            _stateMachine = stateMachine;
            _restartLevelSubscriber = restartLevelSubscriber;
        }

        public async UniTask Enter()
        {
            await _sceneManager.LoadLevel();
            _restartLevelSubscription =
                _restartLevelSubscriber.Subscribe(_ => _stateMachine.EnterState<GameLevelState>().Forget());
        }

        public void Exit()
        {
            _restartLevelSubscription?.Dispose();
        }
    }
}