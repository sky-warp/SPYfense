using _Project.Code.Data.Gameplay;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class AbilityBarView : MonoBehaviour
    {
        [SerializeField] private Image _stunCooldown;
        [SerializeField] private Image _scanCooldown;

        [Inject]
        public void Construct(GameplayConfig config)
        {
            ShowReady(_stunCooldown, config.AbilityCooldownColor);
            ShowReady(_scanCooldown, config.AbilityCooldownColor);
        }

        public void PlayStunCooldown(float duration)
        {
            PlayCooldown(_stunCooldown, duration);
        }

        public void PlayScanCooldown(float duration)
        {
            PlayCooldown(_scanCooldown, duration);
        }

        private static void ShowReady(Image cooldown, Color color)
        {
            cooldown.color = color;
            cooldown.fillAmount = 0f;
        }

        private static void PlayCooldown(Image cooldown, float duration)
        {
            cooldown.DOKill();
            cooldown.fillAmount = 1f;
            cooldown
                .DOFillAmount(0f, duration)
                .SetEase(Ease.Linear)
                .SetLink(cooldown.gameObject);
        }
    }
}