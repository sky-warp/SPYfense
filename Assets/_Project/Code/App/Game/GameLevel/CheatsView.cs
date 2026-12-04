using _Project.Code.Data.Gameplay;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class CheatsView : MonoBehaviour
    {
        [SerializeField] private Toggle _keyboardToggle;
        [SerializeField] private Toggle _fogOfWarToggle;

        private GameplayConfig _config;
        private CoreAvatarView _coreAvatarView;
        private SurveillanceSystem _surveillanceSystem;

        [Inject]
        public void Construct(GameplayConfig config, CoreAvatarView coreAvatarView,
            SurveillanceSystem surveillanceSystem)
        {
            _config = config;
            _coreAvatarView = coreAvatarView;
            _surveillanceSystem = surveillanceSystem;
        }

        private void Start()
        {
            gameObject.SetActive(_config.CheatsEnabled);
            _keyboardToggle.SetIsOnWithoutNotify(_coreAvatarView.MovesByKeyboard);
            _fogOfWarToggle.SetIsOnWithoutNotify(_surveillanceSystem.IsFogOfWarEnabled);
            _keyboardToggle.onValueChanged.AddListener(SwitchMovement);
            _fogOfWarToggle.onValueChanged.AddListener(SwitchFogOfWar);
        }

        private void OnDestroy()
        {
            _keyboardToggle.onValueChanged.RemoveListener(SwitchMovement);
            _fogOfWarToggle.onValueChanged.RemoveListener(SwitchFogOfWar);
        }

        private void SwitchMovement(bool movesByKeyboard)
        {
            _coreAvatarView.MovesByKeyboard = movesByKeyboard;
        }

        private void SwitchFogOfWar(bool isEnabled)
        {
            _surveillanceSystem.IsFogOfWarEnabled = isEnabled;
        }
    }
}