using _Project.Code.Data.Transition;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public class GameStartTransition : MonoBehaviour
    {
        private Image _transitionImage;
        private TransitionConfig _transitionConfig;

        [Inject]
        public void Construct(TransitionConfig transitionConfig)
        {
            _transitionConfig = transitionConfig;
        }

        private void Awake()
        {
            _transitionImage = GetComponent<Image>();
        }

        private void Start()
        {
            StartTransition();
        }

        private void StartTransition()
        {
            DOTween
                .ToAlpha(() => _transitionImage.color, color => _transitionImage.color = color, 0f, _transitionConfig.FadeOutDuration)
                .SetDelay(_transitionConfig.FadeOutDelay)
                .SetEase(_transitionConfig.FadeOutEase)
                .SetLink(gameObject)
                .OnComplete(() => _transitionImage.enabled = false);
        }
    }
}
