using _Project.Code.Data.Transition;
using _Project.Code.App.Game.Spies.Messages;
using _Project.Code.App.Game.Spies.Messages;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public class GameStartTransition : MonoBehaviour
    {
        private Image _transitionImage;
        private TransitionConfig _transitionConfig;
        private IPublisher<LevelReadyMessage> _levelReadyPublisher;

        [Inject]
        public void Construct(TransitionConfig transitionConfig, IPublisher<LevelReadyMessage> levelReadyPublisher)
        {
            _transitionConfig = transitionConfig;
            _levelReadyPublisher = levelReadyPublisher;
        }

        private void Awake()
        {
            _transitionImage = GetComponent<Image>();
        }

        private void Start()
        {
            StartTransition();
        }

        public Tween FadeIn()
        {
            _transitionImage.enabled = true;
            return _transitionImage
                .DOFade(1f, _transitionConfig.FadeInDuration)
                .SetEase(_transitionConfig.FadeInEase);
        }

        private void StartTransition()
        {
            DOTween
                .ToAlpha(() => _transitionImage.color, color => _transitionImage.color = color, 0f,
                    _transitionConfig.FadeOutDuration)
                .SetDelay(_transitionConfig.FadeOutDelay)
                .SetEase(_transitionConfig.FadeOutEase)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    _transitionImage.enabled = false;
                    _levelReadyPublisher.Publish(new LevelReadyMessage());
                });
        }
    }
}