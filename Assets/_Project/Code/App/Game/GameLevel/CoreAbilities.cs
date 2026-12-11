using System;
using _Project.Code.App.Game.Audio;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class CoreAbilities : IInitializable, ITickable, IDisposable, IPausable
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
        private readonly AudioPlayer _audioPlayer;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;

        private IDisposable _startLevelSubscription;
        private float _stunCooldownLeft;
        private float _scanCooldownLeft;
        private bool _isBlocked;
        private bool _isPaused;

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
            AudioPlayer audioPlayer,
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
            _audioPlayer = audioPlayer;
            _startLevelSubscriber = startLevelSubscriber;
        }

        public void Initialize()
        {
            _config.InteractInput.Enable();
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => EnableInput());
        }

        public void Dispose()
        {
            _startLevelSubscription?.Dispose();
            _config.Stun.Input.Disable();
            _config.Scan.Input.Disable();
            _config.InteractInput.Disable();
        }

        public void Pause()
        {
            _isPaused = true;
        }

        public void Resume()
        {
            _isPaused = false;
        }

        public void Tick()
        {
            if (!_gameplaySession.IsRunning || _isPaused)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            _stunCooldownLeft = Mathf.Max(0f, _stunCooldownLeft - deltaTime);
            _scanCooldownLeft = Mathf.Max(0f, _scanCooldownLeft - deltaTime);
            bool isRouting = _prepPhase.RoutingGuard != null;
            bool isBlocked = isRouting || _spySquad.IsAvatarCarrying || _coreAvatarView.IsInRoom;

            if (isBlocked != _isBlocked)
            {
                _isBlocked = isBlocked;
                _abilityBarView.ShowBlocked(isBlocked);
            }

            if (!isBlocked && TryCast(_config.Stun, ref _stunCooldownLeft))
            {
                _surveillanceSystem.Stun(_coreAvatarView.QueryCone(), _config.Stun.Duration);
                _coreAvatarView.ShowPose(_config.Stun);
                _abilityBarView.PlayStunCooldown(_config.Stun.Cooldown);
            }

            if (!isBlocked && TryCast(_config.Scan, ref _scanCooldownLeft))
            {
                _coreAvatarView.Scan(_config.Scan.Duration);
                _coreAvatarView.ShowPose(_config.Scan);
                _audioPlayer.PlayScan();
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
            if (_spySquad.TryInteract(point))
            {
                return;
            }

            if (_toolDrops.TryPickUp(point) || _prepPhase.TryRerouteGuard(point))
            {
                _audioPlayer.PlayClick();
            }
        }

        private void EnableInput()
        {
            _config.Stun.Input.Enable();
            _config.Scan.Input.Enable();
        }

        private static bool TryCast(AbilitySettings ability, ref float cooldownLeft)
        {
            if (cooldownLeft > 0f || !ability.Input.WasPressedThisFrame())
            {
                return false;
            }

            cooldownLeft = ability.Cooldown;
            return true;
        }
    }
}