using System;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelMenuController : IInitializable, ITickable, IDisposable
    {
        private readonly ISubscriber<LevelLostMessage> _levelLostSubscriber;
        private readonly GameplaySession _gameplaySession;
        private readonly PrepPhase _prepPhase;
        private readonly GameplayConfig _config;
        private readonly LevelMenuView _levelMenuView;

        private IDisposable _levelLostSubscription;

        public LevelMenuController(
            ISubscriber<LevelLostMessage> levelLostSubscriber,
            GameplaySession gameplaySession,
            PrepPhase prepPhase,
            GameplayConfig config,
            LevelMenuView levelMenuView)
        {
            _levelLostSubscriber = levelLostSubscriber;
            _gameplaySession = gameplaySession;
            _prepPhase = prepPhase;
            _config = config;
            _levelMenuView = levelMenuView;
        }

        public void Initialize()
        {
            _levelLostSubscription = _levelLostSubscriber.Subscribe(_ => LoseLevel());
            _config.MenuInput.Enable();
        }

        public void Dispose()
        {
            _levelLostSubscription?.Dispose();
            _config.MenuInput.Disable();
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
            bool isPaused = !_gameplaySession.IsPaused;
            _gameplaySession.SetPaused(isPaused);

            if (isPaused)
            {
                _levelMenuView.ShowPaused();
                return;
            }

            _levelMenuView.Hide();
        }

        private void LoseLevel()
        {
            _gameplaySession.Stop();
            _levelMenuView.ShowLost();
        }
    }
}