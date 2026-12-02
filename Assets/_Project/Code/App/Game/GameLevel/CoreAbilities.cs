using System;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class CoreAbilities : IInitializable, ITickable, IDisposable
    {
        private readonly GameplayConfig _config;
        private readonly CoreAvatarView _coreAvatarView;
        private readonly SurveillanceSystem _surveillanceSystem;
        private readonly AbilityBarView _abilityBarView;
        private readonly GameplaySession _gameplaySession;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;

        private IDisposable _startLevelSubscription;
        private float _stunReadyTime;
        private float _scanReadyTime;

        public CoreAbilities(
            GameplayConfig config,
            CoreAvatarView coreAvatarView,
            SurveillanceSystem surveillanceSystem,
            AbilityBarView abilityBarView,
            GameplaySession gameplaySession,
            ISubscriber<StartLevelMessage> startLevelSubscriber)
        {
            _config = config;
            _coreAvatarView = coreAvatarView;
            _surveillanceSystem = surveillanceSystem;
            _abilityBarView = abilityBarView;
            _gameplaySession = gameplaySession;
            _startLevelSubscriber = startLevelSubscriber;
        }

        public void Initialize()
        {
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => EnableInput());
        }

        public void Dispose()
        {
            _startLevelSubscription?.Dispose();
            _config.Stun.Input.Disable();
            _config.Scan.Input.Disable();
        }

        public void Tick()
        {
            if (!_gameplaySession.IsRunning)
            {
                return;
            }

            float time = Time.time;
            
            if (TryCast(_config.Stun, time, ref _stunReadyTime))
            {
                _surveillanceSystem.Stun(_coreAvatarView.QueryCone(), _config.Stun.Duration);
                _abilityBarView.PlayStunCooldown(_config.Stun.Cooldown);
            }

            if (TryCast(_config.Scan, time, ref _scanReadyTime))
            {
                _coreAvatarView.Scan(_config.Scan.Duration);
                _abilityBarView.PlayScanCooldown(_config.Scan.Cooldown);
            }
        }

        private void EnableInput()
        {
            _config.Stun.Input.Enable();
            _config.Scan.Input.Enable();
        }

        private static bool TryCast(AbilitySettings ability, float time, ref float readyTime)
        {
            if (time < readyTime || !ability.Input.WasPressedThisFrame())
            {
                return false;
            }

            readyTime = time + ability.Cooldown;
            return true;
        }
    }
}