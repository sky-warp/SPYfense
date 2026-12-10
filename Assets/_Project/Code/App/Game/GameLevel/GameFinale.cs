using System;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Transition;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class GameFinale : IInitializable, IDisposable
    {
        private readonly ISubscriber<GameWonMessage> _gameWonSubscriber;
        private readonly PauseController _pauseController;
        private readonly TargetItem _item;
        private readonly GameStartTransition _transition;
        private readonly LevelMenuView _levelMenuView;
        private readonly FinaleConfig _config;
        private readonly RectTransform _spot;

        private IDisposable _gameWonSubscription;

        public GameFinale(
            ISubscriber<GameWonMessage> gameWonSubscriber,
            PauseController pauseController,
            TargetItem item,
            GameStartTransition transition,
            LevelMenuView levelMenuView,
            FinaleConfig config,
            RectTransform spot)
        {
            _gameWonSubscriber = gameWonSubscriber;
            _pauseController = pauseController;
            _item = item;
            _transition = transition;
            _levelMenuView = levelMenuView;
            _config = config;
            _spot = spot;
        }

        public void Initialize()
        {
            _gameWonSubscription = _gameWonSubscriber.Subscribe(_ => Play());
        }

        public void Dispose()
        {
            _gameWonSubscription?.Dispose();
        }

        private void Play()
        {
            _pauseController.Pause();

            DOTween.Sequence()
                .Append(_item.PlayFinale(_spot))
                .AppendInterval(_config.BlackoutDelay)
                .Append(_transition.FadeIn())
                .Append(_levelMenuView.FadeInWon())
                .AppendInterval(_config.ButtonsDelay)
                .AppendCallback(_levelMenuView.ShowWonButtons)
                .SetLink(_levelMenuView.gameObject);
        }
    }
}