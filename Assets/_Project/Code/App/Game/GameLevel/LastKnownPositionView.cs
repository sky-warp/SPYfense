using System;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.Data.Gameplay;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LastKnownPositionView : MonoBehaviour, IPausable
    {
        private GameplayConfig _config;
        private LevelView _levelView;
        private ISubscriber<LastKnownPositionMessage> _lastKnownPositionSubscriber;
        private IDisposable _lastKnownPositionSubscription;

        [Inject]
        public void Construct(GameplayConfig config, LevelView levelView,
            ISubscriber<LastKnownPositionMessage> lastKnownPositionSubscriber)
        {
            _config = config;
            _levelView = levelView;
            _lastKnownPositionSubscriber = lastKnownPositionSubscriber;
        }

        private void Start()
        {
            _lastKnownPositionSubscription = _lastKnownPositionSubscriber.Subscribe(message => Show(message.Position));
        }

        private void OnDestroy()
        {
            _lastKnownPositionSubscription?.Dispose();
        }

        public void Pause()
        {
            DOTween.Pause(this);
        }

        public void Resume()
        {
            DOTween.Play(this);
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
                .SetId(this)
                .SetLink(hologram.gameObject)
                .OnComplete(() => Destroy(hologram.gameObject));
        }
    }
}