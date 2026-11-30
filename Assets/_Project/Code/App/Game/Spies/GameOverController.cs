using System;
using MessagePipe;
using VContainer.Unity;

namespace _Project.Code.App.Game.Spies
{
    public sealed class GameOverController : IInitializable, IDisposable
    {
        private readonly ISubscriber<SpyEscapedMessage> _spyEscapedSubscriber;
        private readonly GameplaySession _gameplaySession;
        private readonly GameOverView _gameOverView;

        private IDisposable _subscription;

        public GameOverController(
            ISubscriber<SpyEscapedMessage> spyEscapedSubscriber,
            GameplaySession gameplaySession,
            GameOverView gameOverView)
        {
            _spyEscapedSubscriber = spyEscapedSubscriber;
            _gameplaySession = gameplaySession;
            _gameOverView = gameOverView;
        }

        public void Initialize()
        {
            _gameOverView.Hide();
            _subscription = _spyEscapedSubscriber.Subscribe(_ => EndGame());
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }

        private void EndGame()
        {
            _gameplaySession.Stop();
            _gameOverView.Show();
        }
    }
}
