using System;
using _Project.Code.App.Game.Audio;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.Spies.Messages;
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
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;
        private readonly ISubscriber<LevelLostMessage> _levelLostSubscriber;
        private readonly ISubscriber<GameWonMessage> _gameWonSubscriber;
        private readonly MusicPlayer _musicPlayer;
        private readonly AudioConfig _audioConfig;

        private IDisposable _subscriptions;

        public GameLevelState(
            CustomSceneManager sceneManager,
            GameStateMachine stateMachine,
            ISubscriber<RestartLevelMessage> restartLevelSubscriber,
            ISubscriber<ExitToMainMenuMessage> exitToMainMenuSubscriber,
            ISubscriber<StartLevelMessage> startLevelSubscriber,
            ISubscriber<LevelLostMessage> levelLostSubscriber,
            ISubscriber<GameWonMessage> gameWonSubscriber,
            MusicPlayer musicPlayer,
            AudioConfig audioConfig)
        {
            _sceneManager = sceneManager;
            _stateMachine = stateMachine;
            _restartLevelSubscriber = restartLevelSubscriber;
            _exitToMainMenuSubscriber = exitToMainMenuSubscriber;
            _startLevelSubscriber = startLevelSubscriber;
            _levelLostSubscriber = levelLostSubscriber;
            _gameWonSubscriber = gameWonSubscriber;
            _musicPlayer = musicPlayer;
            _audioConfig = audioConfig;
        }

        public async UniTask Enter()
        {
            await _sceneManager.LoadLevel();
            
            _musicPlayer.Play(_audioConfig.LevelTheme);
            
            _subscriptions = DisposableBag.Create(
                _restartLevelSubscriber.Subscribe(_ => _stateMachine.EnterState<GameLevelState>().Forget()),
                _exitToMainMenuSubscriber.Subscribe(_ => _stateMachine.EnterState<MainMenuState>().Forget()),
                _startLevelSubscriber.Subscribe(_ => _musicPlayer.MarkPrepPhaseEnded()),
                _levelLostSubscriber.Subscribe(_ => _musicPlayer.Pause()),
                _gameWonSubscriber.Subscribe(_ => _musicPlayer.Pause()));
        }

        public void Exit()
        {
            _musicPlayer.Stop();
            _subscriptions?.Dispose();
        }
    }
}