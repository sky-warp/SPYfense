using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Gameplay;
using _Project.Code.Data.Transition;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.Spies
{
    [DisallowMultipleComponent]
    public sealed class TargetItem : MonoBehaviour
    {
        [SerializeField] private Image _image;
        [SerializeField] private Image _healthBar;
        [SerializeField] private Image _flash;

        public Transform Holder { get; private set; }
        public bool IsAtHome { get; private set; } = true;
        public bool IsBroken => _health <= 0f;

        private GameplayConfig _config;
        private FinaleConfig _finaleConfig;
        private Transform _home;
        private Transform _boardRoot;
        private float _health;
        private float _awayTime;
        private bool _isDrawnByHolder;

        [Inject]
        public void Construct(GameplayConfig config, FinaleConfig finaleConfig, LevelBoard board)
        {
            _config = config;
            _finaleConfig = finaleConfig;
            _health = config.ItemHealth;
            _home = board.TargetRoom.RectTransform;
            _boardRoot = board.BoardRoot;
            transform.position = _home.position;
        }

        private void LateUpdate()
        {
            if (Holder != null)
            {
                transform.position = Holder.position;
            }

            _image.sprite = QuerySprite();
        }

        public void PickUp(Transform holder, bool isDrawnByHolder)
        {
            Holder = holder;
            _isDrawnByHolder = isDrawnByHolder;
            IsAtHome = false;
            transform.SetParent(holder.parent, true);
            transform.SetAsLastSibling();
        }

        public void Drop()
        {
            Holder = null;
            _isDrawnByHolder = false;
            transform.SetParent(_boardRoot, true);
        }

        public void ReturnHome()
        {
            Drop();

            IsAtHome = true;
            transform.position = _home.position;
        }

        public void Reveal(bool isRevealed)
        {
            _image.enabled = isRevealed && !_isDrawnByHolder;
            _healthBar.enabled = isRevealed;
        }

        public void Wear(float deltaTime)
        {
            _awayTime += deltaTime;
            _health = Mathf.Max(0f, _health - _config.ItemHealthLossPerSecond * deltaTime);
            _healthBar.fillAmount = _health / _config.ItemHealth;
        }

        public Sequence PlayFinale(RectTransform spot)
        {
            Drop();
            enabled = false;
            _healthBar.enabled = false;
            _image.enabled = true;
            _image.sprite = _config.ItemAwaySprite;
            _flash.gameObject.SetActive(true);
            _flash.transform.localScale = Vector3.zero;
            transform.SetParent(spot);

            float scale = spot.rect.width / _image.rectTransform.rect.width;

            Sequence finale = DOTween.Sequence()
                .Append(transform.DOLocalMove(Vector3.zero, _finaleConfig.GrowDuration).SetEase(_finaleConfig.GrowEase))
                .Join(transform.DOScale(scale, _finaleConfig.GrowDuration).SetEase(_finaleConfig.GrowEase));

            for (int blink = 0; blink < _finaleConfig.BlinkCount; blink++)
            {
                finale
                    .AppendInterval(_finaleConfig.BlinkInterval)
                    .AppendCallback(() => _image.sprite = _config.ItemBlinkSprite)
                    .AppendInterval(_finaleConfig.BlinkDuration)
                    .AppendCallback(() => _image.sprite = _config.ItemAwaySprite);
            }

            return finale
                .AppendInterval(_finaleConfig.BlinkInterval)
                .Append(_flash.transform.DOScale(1f, _finaleConfig.FlashInDuration))
                .AppendCallback(() => _image.sprite = _finaleConfig.FinalCoreSprite)
                .AppendInterval(_finaleConfig.FlashHoldDuration)
                .Append(_flash.DOFade(0f, _finaleConfig.FlashOutDuration));
        }

        private Sprite QuerySprite()
        {
            if (IsAtHome)
            {
                return _config.ItemHomeSprite;
            }

            float blinkCycle = _config.ItemBlinkInterval + _config.ItemBlinkDuration;

            return Mathf.Repeat(_awayTime, blinkCycle) < _config.ItemBlinkInterval
                ? _config.ItemAwaySprite
                : _config.ItemBlinkSprite;
        }
    }
}