using System;
using System.Collections.Generic;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LastKnownPositionView : MonoBehaviour, IPausable
    {
        private readonly Dictionary<SpyAgent, CanvasGroup> _holograms = new();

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
            _lastKnownPositionSubscription = _lastKnownPositionSubscriber.Subscribe(Show);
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

        private void Show(LastKnownPositionMessage message)
        {
            if (_config.LastKnownPositionPrefab == null)
            {
                return;
            }

            CanvasGroup hologram = GetHologram(message.Spy);

            DOTween.Kill(hologram);

            hologram.transform.position = _levelView.ToWorld(message.Position);
            hologram.alpha = 1f;
            hologram.gameObject.SetActive(true);

            Sprite lastKnownSprite = message.Spy.LastKnownSprite;
            if (lastKnownSprite != null && hologram.TryGetComponent(out Image image))
            {
                image.sprite = lastKnownSprite;
            }

            float fadeDuration = Mathf.Min(_config.LastKnownPositionFadeDuration, _config.LastKnownPositionDuration);

            DOTween
                .To(() => hologram.alpha, alpha => hologram.alpha = alpha, 0f, fadeDuration)
                .SetDelay(_config.LastKnownPositionDuration - fadeDuration)
                .SetId(this)
                .SetTarget(hologram)
                .SetLink(hologram.gameObject)
                .OnComplete(() => hologram.gameObject.SetActive(false));
        }

        private CanvasGroup GetHologram(SpyAgent spy)
        {
            if (_holograms.TryGetValue(spy, out CanvasGroup hologram))
            {
                return hologram;
            }

            RectTransform instance = Instantiate(_config.LastKnownPositionPrefab, transform);
            if (!instance.TryGetComponent(out hologram))
            {
                hologram = instance.gameObject.AddComponent<CanvasGroup>();
            }

            _holograms.Add(spy, hologram);
            return hologram;
        }
    }
}