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
        [SerializeField] private Image _healthBar;

        private GameplayConfig _config;
        private Vector3 _homePosition;
        private float _health;

        [Inject]
        public void Construct(GameplayConfig config, LevelBoard board)
        {
            _config = config;
            _health = config.ItemHealth;
            _homePosition = board.TargetRoom.RectTransform.position;
            transform.position = _homePosition;
        }

        private void LateUpdate()
        {
            if (Holder != null)
            {
                transform.position = Holder.position;
            }
        }

        public Transform Holder { get; private set; }
        public bool IsAtHome { get; private set; } = true;
        public bool IsBroken => _health <= 0f;

        public void PickUp(Transform holder)
        {
            Holder = holder;
            IsAtHome = false;
            transform.SetAsLastSibling();
        }

        public void Drop()
        {
            Holder = null;
        }

        public void ReturnHome()
        {
            Drop();
            IsAtHome = true;
            transform.position = _homePosition;
        }

        public void Wear(float deltaTime)
        {
            _health = Mathf.Max(0f, _health - _config.ItemHealthLossPerSecond * deltaTime);
            _healthBar.fillAmount = _health / _config.ItemHealth;
        }
    }
}