using _Project.Code.App.Game.PauseSystem;
using _Project.Code.Data.Gameplay;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class AbilityBarView : MonoBehaviour, IPausable
    {
        private const float ReadyAlpha = 1f;

        [SerializeField] private Image _stunCooldown;
        [SerializeField] private Image _scanCooldown;

        private CanvasGroup _canvasGroup;
        private float _blockedAlpha;

        [Inject]
        public void Construct(GameplayConfig config)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _blockedAlpha = config.AbilityBlockedAlpha;
            ShowReady(_stunCooldown, config.AbilityCooldownColor);
            ShowReady(_scanCooldown, config.AbilityCooldownColor);
        }

        public void ShowBlocked(bool isBlocked)
        {
            _canvasGroup.alpha = isBlocked ? _blockedAlpha : ReadyAlpha;
        }

        public void PlayStunCooldown(float duration)
        {
            PlayCooldown(_stunCooldown, duration);
        }

        public void PlayScanCooldown(float duration)
        {
            PlayCooldown(_scanCooldown, duration);
        }

        public void Pause()
        {
            DOTween.Pause(this);
        }

        public void Resume()
        {
            DOTween.Play(this);
        }

        private void PlayCooldown(Image cooldown, float duration)
        {
            cooldown.DOKill();
            cooldown.fillAmount = 1f;
            cooldown
                .DOFillAmount(0f, duration)
                .SetEase(Ease.Linear)
                .SetId(this)
                .SetLink(cooldown.gameObject);
        }

        private static void ShowReady(Image cooldown, Color color)
        {
            cooldown.color = color;
            cooldown.fillAmount = 0f;
        }
    }
}