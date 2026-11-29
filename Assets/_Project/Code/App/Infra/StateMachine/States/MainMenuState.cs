using System;
using _Project.Code.App.Game.MainMenu;
using _Project.Code.App.Infra.SceneManagment;
using Cysharp.Threading.Tasks;
using MessagePipe;

namespace _Project.Code.App.Infra.StateMachine.States
{
    public sealed class MainMenuState : IStateable
    {
        private readonly CustomSceneManager _sceneManager;
        private readonly GameStateMachine _stateMachine;
        private readonly ISubscriber<StartGameMessage> _startGameSubscriber;

        private IDisposable _startGameSubscription;

        public MainMenuState(
            CustomSceneManager sceneManager,
            GameStateMachine stateMachine,
            ISubscriber<StartGameMessage> startGameSubscriber)
        {
            _sceneManager = sceneManager;
            _stateMachine = stateMachine;
            _startGameSubscriber = startGameSubscriber;
        }

        public async UniTask Enter()
        {
            await _sceneManager.LoadMainMenu();
            _startGameSubscription = _startGameSubscriber.Subscribe(_ => _stateMachine.EnterState<GameLevelState>().Forget());
        }

        public void Exit()
        {
            _startGameSubscription?.Dispose();
        }
    }
}
