using _Project.Code.Data.Gameplay;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelCheats : ITickable
    {
        private readonly GameplayConfig _config;
        private readonly SurveillanceSystem _surveillanceSystem;

        public LevelCheats(GameplayConfig config, SurveillanceSystem surveillanceSystem)
        {
            _config = config;
            _surveillanceSystem = surveillanceSystem;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            if (!_config.CheatsEnabled || keyboard == null)
            {
                return;
            }

            if (keyboard[_config.FogOfWarCheatKey].wasPressedThisFrame)
            {
                _surveillanceSystem.ToggleFogOfWar();
            }
        }
    }
}
