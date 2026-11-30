using System;
using _Project.Code.Data.Gameplay;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LastKnownPositionView : MonoBehaviour
    {
        private GameplayConfig _config;
        private LevelView _levelView;
        private ISubscriber<SpySpottedMessage> _spySpottedSubscriber;
        private IDisposable _spySpottedSubscription;

        [Inject]
        public void Construct(GameplayConfig config, LevelView levelView, ISubscriber<SpySpottedMessage> spySpottedSubscriber)
        {
            _config = config;
            _levelView = levelView;
            _spySpottedSubscriber = spySpottedSubscriber;
        }

        private void Start()
        {
            _spySpottedSubscription = _spySpottedSubscriber.Subscribe(message => Show(message.Position));
        }

        private void OnDestroy()
        {
            _spySpottedSubscription?.Dispose();
        }

        private void Show(Vector2 position)
        {
            if (_config.LastKnownPositionPrefab == null)
            {
                return;
            }

            RectTransform hologram = Instantiate(_config.LastKnownPositionPrefab, transform);
            hologram.position = _levelView.ToWorld(position);

            CanvasGroup canvasGroup = hologram.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = hologram.gameObject.AddComponent<CanvasGroup>();
            }

            float fadeDuration = Mathf.Min(_config.LastKnownPositionFadeDuration, _config.LastKnownPositionDuration);
            DOTween
                .To(() => canvasGroup.alpha, alpha => canvasGroup.alpha = alpha, 0f, fadeDuration)
                .SetDelay(_config.LastKnownPositionDuration - fadeDuration)
                .SetLink(hologram.gameObject)
                .OnComplete(() => Destroy(hologram.gameObject));
        }
    }
}
