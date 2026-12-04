using System;
using _Project.Code.App.Game.GameLevel;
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
        private readonly LevelProgress _levelProgress;

        private IDisposable _startGameSubscription;

        public MainMenuState(
            CustomSceneManager sceneManager,
            GameStateMachine stateMachine,
            ISubscriber<StartGameMessage> startGameSubscriber,
            LevelProgress levelProgress)
        {
            _sceneManager = sceneManager;
            _stateMachine = stateMachine;
            _startGameSubscriber = startGameSubscriber;
            _levelProgress = levelProgress;
        }

        public async UniTask Enter()
        {
            await _sceneManager.LoadMainMenu();
            _startGameSubscription = _startGameSubscriber.Subscribe(_ => StartGame());
        }

        public void Exit()
        {
            _startGameSubscription?.Dispose();
        }

        private void StartGame()
        {
            _levelProgress.Reset();
            _stateMachine.EnterState<GameLevelState>().Forget();
        }
    }
}