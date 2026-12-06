using System;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class CoreAbilities : IInitializable, ITickable, IDisposable
    {
        private readonly GameplayConfig _config;
        private readonly CoreAvatarView _coreAvatarView;
        private readonly LevelView _levelView;
        private readonly SurveillanceSystem _surveillanceSystem;
        private readonly AbilityBarView _abilityBarView;
        private readonly GameplaySession _gameplaySession;
        private readonly SpySquadController _spySquad;
        private readonly PrepPhase _prepPhase;
        private readonly ToolDrops _toolDrops;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;

        private IDisposable _startLevelSubscription;
        private float _stunReadyTime;
        private float _scanReadyTime;
        private bool _isBlocked;

        public CoreAbilities(
            GameplayConfig config,
            CoreAvatarView coreAvatarView,
            LevelView levelView,
            SurveillanceSystem surveillanceSystem,
            AbilityBarView abilityBarView,
            GameplaySession gameplaySession,
            SpySquadController spySquad,
            PrepPhase prepPhase,
            ToolDrops toolDrops,
            ISubscriber<StartLevelMessage> startLevelSubscriber)
        {
            _config = config;
            _coreAvatarView = coreAvatarView;
            _levelView = levelView;
            _surveillanceSystem = surveillanceSystem;
            _abilityBarView = abilityBarView;
            _gameplaySession = gameplaySession;
            _spySquad = spySquad;
            _prepPhase = prepPhase;
            _toolDrops = toolDrops;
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
            _config.InteractInput.Disable();
        }

        public void Tick()
        {
            if (!_gameplaySession.IsRunning || _gameplaySession.IsPaused)
            {
                return;
            }

            float time = Time.time;
            bool isRouting = _prepPhase.RoutingGuard != null;
            bool isBlocked = isRouting || _spySquad.IsAvatarCarrying;

            if (isBlocked != _isBlocked)
            {
                _isBlocked = isBlocked;
                _abilityBarView.ShowBlocked(isBlocked);
            }

            if (!isBlocked && TryCast(_config.Stun, time, ref _stunReadyTime))
            {
                _surveillanceSystem.Stun(_coreAvatarView.QueryCone(), _config.Stun.Duration);
                _abilityBarView.PlayStunCooldown(_config.Stun.Cooldown);
            }

            if (!isBlocked && TryCast(_config.Scan, time, ref _scanReadyTime))
            {
                _coreAvatarView.Scan(_config.Scan.Duration);
                _abilityBarView.PlayScanCooldown(_config.Scan.Cooldown);
            }

            Pointer pointer = Pointer.current;
            if (!isRouting && pointer != null && _config.InteractInput.WasPressedThisFrame())
            {
                Interact(_levelView.ScreenToLocal(pointer.position.ReadValue()));
            }
        }

        private void Interact(Vector2 point)
        {
            if (!_spySquad.TryInteract(point))
            {
                _toolDrops.TryPickUp(point);
            }
        }

        private void EnableInput()
        {
            _config.Stun.Input.Enable();
            _config.Scan.Input.Enable();
            _config.InteractInput.Enable();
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