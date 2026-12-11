using System;
using _Project.Code.App.Game.Audio;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Audio;
using _Project.Code.Data.Transition;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class GameFinale : IInitializable, IDisposable
    {
        private readonly ISubscriber<GameWonMessage> _gameWonSubscriber;
        private readonly PauseController _pauseController;
        private readonly AudioPlayer _audioPlayer;
        private readonly AudioConfig _audioConfig;
        private readonly TargetItem _item;
        private readonly GameStartTransition _transition;
        private readonly LevelMenuView _levelMenuView;
        private readonly FinaleConfig _config;
        private readonly TransitionConfig _transitionConfig;
        private readonly RectTransform _spot;
        private readonly Image _banner;

        private IDisposable _gameWonSubscription;

        public GameFinale(
            ISubscriber<GameWonMessage> gameWonSubscriber,
            PauseController pauseController,
            AudioPlayer audioPlayer,
            AudioConfig audioConfig,
            TargetItem item,
            GameStartTransition transition,
            LevelMenuView levelMenuView,
            FinaleConfig config,
            TransitionConfig transitionConfig,
            RectTransform spot,
            Image banner)
        {
            _gameWonSubscriber = gameWonSubscriber;
            _pauseController = pauseController;
            _audioPlayer = audioPlayer;
            _audioConfig = audioConfig;
            _item = item;
            _transition = transition;
            _levelMenuView = levelMenuView;
            _config = config;
            _transitionConfig = transitionConfig;
            _spot = spot;
            _banner = banner;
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
            _audioPlayer.FadeOut();
            _pauseController.Pause();

            DOTween.Sequence()
                .Append(_item.PlayFinale(_spot))
                .AppendCallback(PlayFinaleTheme)
                .AppendInterval(_config.BlackoutDelay)
                .Append(_transition.FadeIn())
                .Append(_banner
                    .DOFade(1f, _transitionConfig.FadeInDuration)
                    .SetEase(_transitionConfig.FadeInEase))
                .Append(_levelMenuView.FadeInWon())
                .AppendInterval(_config.ButtonsDelay)
                .AppendCallback(_levelMenuView.ShowWonButtons)
                .SetLink(_levelMenuView.gameObject);
        }

        private void PlayFinaleTheme()
        {
            _audioPlayer.Play(_audioConfig.FinaleTheme);
        }
    }
}