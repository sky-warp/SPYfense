using _Project.Code.Data.Gameplay;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class MovementCheatView : MonoBehaviour
    {
        [SerializeField] private Toggle _keyboardToggle;

        private GameplayConfig _config;
        private CoreAvatarView _coreAvatarView;

        [Inject]
        public void Construct(GameplayConfig config, CoreAvatarView coreAvatarView)
        {
            _config = config;
            _coreAvatarView = coreAvatarView;
        }

        private void Start()
        {
            gameObject.SetActive(_config.CheatsEnabled);
            _keyboardToggle.SetIsOnWithoutNotify(_coreAvatarView.MovesByKeyboard);
            _keyboardToggle.onValueChanged.AddListener(SwitchMovement);
        }

        private void OnDestroy()
        {
            _keyboardToggle.onValueChanged.RemoveListener(SwitchMovement);
        }

        private void SwitchMovement(bool movesByKeyboard)
        {
            _coreAvatarView.MovesByKeyboard = movesByKeyboard;
        }
    }
}