using System;
using _Project.Code.App.Game.Audio;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Infra.SceneManagment;
using _Project.Code.Data.Audio;
using Cysharp.Threading.Tasks;
using MessagePipe;

namespace _Project.Code.App.Infra.StateMachine.States
{
    public sealed class GameLevelState : IStateable
    {
        private readonly CustomSceneManager _sceneManager;
        private readonly GameStateMachine _stateMachine;
        private readonly ISubscriber<RestartLevelMessage> _restartLevelSubscriber;
        private readonly ISubscriber<ExitToMainMenuMessage> _exitToMainMenuSubscriber;
        private readonly MusicPlayer _musicPlayer;
        private readonly AudioConfig _audioConfig;

        private IDisposable _restartLevelSubscription;
        private IDisposable _exitToMainMenuSubscription;

        public GameLevelState(
            CustomSceneManager sceneManager,
            GameStateMachine stateMachine,
            ISubscriber<RestartLevelMessage> restartLevelSubscriber,
            ISubscriber<ExitToMainMenuMessage> exitToMainMenuSubscriber,
            MusicPlayer musicPlayer,
            AudioConfig audioConfig)
        {
            _sceneManager = sceneManager;
            _stateMachine = stateMachine;
            _restartLevelSubscriber = restartLevelSubscriber;
            _exitToMainMenuSubscriber = exitToMainMenuSubscriber;
            _musicPlayer = musicPlayer;
            _audioConfig = audioConfig;
        }

        public async UniTask Enter()
        {
            await _sceneManager.LoadLevel();
            _musicPlayer.Play(_audioConfig.LevelTheme);
            _restartLevelSubscription =
                _restartLevelSubscriber.Subscribe(_ => _stateMachine.EnterState<GameLevelState>().Forget());
            _exitToMainMenuSubscription =
                _exitToMainMenuSubscriber.Subscribe(_ => _stateMachine.EnterState<MainMenuState>().Forget());
        }

        public void Exit()
        {
            _musicPlayer.Stop();
            _restartLevelSubscription?.Dispose();
            _exitToMainMenuSubscription?.Dispose();
        }
    }
}