using _Project.Code.Data.Gameplay;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class CheatsView : MonoBehaviour
    {
        [SerializeField] private Toggle _fogOfWarToggle;

        private GameplayConfig _config;
        private SurveillanceSystem _surveillanceSystem;

        [Inject]
        public void Construct(GameplayConfig config, SurveillanceSystem surveillanceSystem)
        {
            _config = config;
            _surveillanceSystem = surveillanceSystem;
        }

        private void Start()
        {
            gameObject.SetActive(_config.CheatsEnabled);
            _fogOfWarToggle.SetIsOnWithoutNotify(_surveillanceSystem.IsFogOfWarEnabled);
            _fogOfWarToggle.onValueChanged.AddListener(SwitchFogOfWar);
        }

        private void OnDestroy()
        {
            _fogOfWarToggle.onValueChanged.RemoveListener(SwitchFogOfWar);
        }

        private void SwitchFogOfWar(bool isEnabled)
        {
            _surveillanceSystem.IsFogOfWarEnabled = isEnabled;
        }
    }
}