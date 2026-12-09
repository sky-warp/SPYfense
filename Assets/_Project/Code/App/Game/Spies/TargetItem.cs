using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Gameplay;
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

        private GameplayConfig _config;
        private Transform _home;
        private float _health;
        private float _awayTime;
        private bool _isDrawnByHolder;

        [Inject]
        public void Construct(GameplayConfig config, LevelBoard board)
        {
            _config = config;
            _health = config.ItemHealth;
            _home = board.TargetRoom.RectTransform;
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

        public Transform Holder { get; private set; }
        public bool IsAtHome { get; private set; } = true;
        public bool IsBroken => _health <= 0f;

        public void PickUp(Transform holder, bool isDrawnByHolder)
        {
            Holder = holder;
            _isDrawnByHolder = isDrawnByHolder;
            IsAtHome = false;
            transform.SetAsLastSibling();
        }

        public void Drop()
        {
            Holder = null;
            _isDrawnByHolder = false;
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