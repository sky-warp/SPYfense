using System;
using System.Threading;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies;
using _Project.Code.App.Game.Spies.Messages;
using _Project.Code.Data.Gameplay;
using Cysharp.Threading.Tasks;
using MessagePipe;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelMenuController : IInitializable, ITickable, IDisposable
    {
        private readonly ISubscriber<LevelLostMessage> _levelLostSubscriber;
        private readonly ISubscriber<LevelWonMessage> _levelWonSubscriber;

        private readonly IPublisher<RestartLevelMessage> _restartLevelPublisher;
        private readonly IPublisher<GameWonMessage> _gameWonPublisher;

        private readonly GameplaySession _gameplaySession;
        private readonly PauseController _pauseController;
        private readonly LevelProgress _levelProgress;
        private readonly PrepPhase _prepPhase;
        private readonly GameplayConfig _config;
        private readonly LevelMenuView _levelMenuView;
        private readonly CancellationTokenSource _disposeCancellation = new();

        private IDisposable _levelLostSubscription;
        private IDisposable _levelWonSubscription;

        public LevelMenuController(
            ISubscriber<LevelLostMessage> levelLostSubscriber,
            ISubscriber<LevelWonMessage> levelWonSubscriber,
            IPublisher<RestartLevelMessage> restartLevelPublisher,
            IPublisher<GameWonMessage> gameWonPublisher,
            GameplaySession gameplaySession,
            PauseController pauseController,
            LevelProgress levelProgress,
            PrepPhase prepPhase,
            GameplayConfig config,
            LevelMenuView levelMenuView)
        {
            _levelLostSubscriber = levelLostSubscriber;
            _levelWonSubscriber = levelWonSubscriber;
            _restartLevelPublisher = restartLevelPublisher;
            _gameWonPublisher = gameWonPublisher;
            _gameplaySession = gameplaySession;
            _pauseController = pauseController;
            _levelProgress = levelProgress;
            _prepPhase = prepPhase;
            _config = config;
            _levelMenuView = levelMenuView;
        }

        public void Initialize()
        {
            _levelLostSubscription = _levelLostSubscriber.Subscribe(_ => LoseLevel());
            _levelWonSubscription = _levelWonSubscriber.Subscribe(_ => WinLevel());
            _config.MenuInput.Enable();
        }

        public void Dispose()
        {
            _levelLostSubscription?.Dispose();
            _levelWonSubscription?.Dispose();
            _config.MenuInput.Disable();
            _disposeCancellation.Cancel();
            _disposeCancellation.Dispose();
        }

        public void Tick()
        {
            if (!_gameplaySession.IsRunning || !_config.MenuInput.WasPressedThisFrame())
            {
                return;
            }

            if (_prepPhase.RoutingGuard != null)
            {
                _prepPhase.CancelRoute();
                return;
            }

            TogglePause();
        }

        private void TogglePause()
        {
            if (_pauseController.IsPaused)
            {
                _pauseController.Resume();
                _levelMenuView.Hide();
                return;
            }

            _pauseController.Pause();
            _levelMenuView.ShowPaused();
        }

        private void LoseLevel()
        {
            _gameplaySession.Stop();
            _levelMenuView.ShowLost();
        }

        private void WinLevel()
        {
            _gameplaySession.Stop();

            if (_levelProgress.TryAdvance())
            {
                LoadNextLevelAsync(_disposeCancellation.Token).Forget();
                return;
            }

            _levelProgress.Reset();
            _levelMenuView.ShowWon();
            _gameWonPublisher.Publish(new GameWonMessage());
        }

        private async UniTaskVoid LoadNextLevelAsync(CancellationToken cancellationToken)
        {
            bool isCancelled = await UniTask
                .Delay(TimeSpan.FromSeconds(_config.NextLevelDelay), cancellationToken: cancellationToken)
                .SuppressCancellationThrow();

            if (!isCancelled)
            {
                _restartLevelPublisher.Publish(new RestartLevelMessage());
            }
        }
    }
}