using System;
using _Project.Code.Data.Transition;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.MainMenu
{
    public class MainMenuView : MonoBehaviour, IDisposable
    {
        [SerializeField] private Button _startButton;
        [SerializeField] private Image _transitionImage;

        private IPublisher<StartGameMessage> _startGamePublisher;
        private TransitionConfig _transitionConfig;

        [Inject]
        public void Construct(IPublisher<StartGameMessage> startGamePublisher, TransitionConfig transitionConfig)
        {
            _startGamePublisher = startGamePublisher;
            _transitionConfig = transitionConfig;
        }

        private void Awake()
        {
            _startButton.onClick.AddListener(AnimateMainMenuTransitionToTheMainLevel);
        }

        private void AnimateMainMenuTransitionToTheMainLevel()
        {
            _startButton.interactable = false;

            DOTween
                .ToAlpha(() => _transitionImage.color, color => _transitionImage.color = color, 1f, _transitionConfig.FadeInDuration)
                .SetEase(_transitionConfig.FadeInEase)
                .SetLink(gameObject)
                .OnComplete(() => _startGamePublisher.Publish(new StartGameMessage()));
        }

        public void Dispose()
        {
            _startButton.onClick.RemoveAllListeners();
        }
    }
}
