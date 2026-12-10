using System;
using System.Collections.Generic;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.Guardian;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class SurveillanceSystem : IInitializable, ITickable, IDisposable, IPausable
    {
        private readonly PrepPhase _prepPhase;
        private readonly LevelGrid _grid;
        private readonly LevelView _levelView;
        private readonly CoreAvatarView _coreAvatarView;
        private readonly GameplayConfig _config;
        private readonly GuardConfig _guardConfig;
        private readonly SpyWaveSpawner _spyWaveSpawner;
        private readonly ProjectileSystem _projectiles;
        private readonly TargetItem _item;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;
        private readonly IPublisher<LastKnownPositionMessage> _lastKnownPositionPublisher;
        private readonly List<SpyAgent> _spies = new();
        private readonly List<GuardDuty> _guards = new();
        private readonly List<VisionCone> _visionCones = new();

        private IDisposable _startLevelSubscription;
        private VisionCone _avatarCone;
        private bool _isWatching;
        private bool _isPaused;

        public bool IsFogOfWarEnabled { get; set; } = true;

        public SurveillanceSystem(
            PrepPhase prepPhase,
            LevelGrid grid,
            LevelView levelView,
            CoreAvatarView coreAvatarView,
            GameplayConfig config,
            GuardConfig guardConfig,
            SpyWaveSpawner spyWaveSpawner,
            ProjectileSystem projectiles,
            TargetItem item,
            ISubscriber<StartLevelMessage> startLevelSubscriber,
            IPublisher<LastKnownPositionMessage> lastKnownPositionPublisher)
        {
            _prepPhase = prepPhase;
            _grid = grid;
            _levelView = levelView;
            _coreAvatarView = coreAvatarView;
            _config = config;
            _guardConfig = guardConfig;
            _spyWaveSpawner = spyWaveSpawner;
            _projectiles = projectiles;
            _item = item;
            _startLevelSubscriber = startLevelSubscriber;
            _lastKnownPositionPublisher = lastKnownPositionPublisher;
        }

        public void Initialize()
        {
            _spyWaveSpawner.SpySpawned += OnSpySpawned;
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => StartWatching());
        }

        public void Dispose()
        {
            _spyWaveSpawner.SpySpawned -= OnSpySpawned;
            _startLevelSubscription?.Dispose();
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
            if (!_isWatching || _isPaused)
            {
                return;
            }

            EnlistNewGuards();
            RemoveMissingSpies();
            _avatarCone = _coreAvatarView.QueryCone();
            foreach (SpyAgent spy in _spies)
            {
                Vector2 position = _levelView.ToLocal(spy.transform.position);
                if (IsTouchedByGuard(position))
                {
                    spy.Kill();
                    continue;
                }

                Observe(spy, position);
            }

            Vector2 itemPosition = _levelView.ToLocal(_item.transform.position);
            _item.Reveal(IsRevealed(IsWatched(itemPosition), itemPosition));

            float deltaTime = Time.deltaTime;
            foreach (GuardDuty guard in _guards)
            {
                guard.Tick(deltaTime);
            }

            _projectiles.Tick(deltaTime, _spies);
        }

        public void Stun(VisionCone cone, float duration)
        {
            RemoveMissingSpies();
            
            foreach (SpyAgent spy in _spies)
            {
                if (cone.CanSee(_levelView.ToLocal(spy.transform.position), _grid))
                {
                    spy.Stun(duration);
                }
            }
        }

        public IReadOnlyList<VisionCone> QueryVisionCones()
        {
            _visionCones.Clear();
            IReadOnlyList<Watcher> watchers = _prepPhase.Watchers;
            for (int index = 0; index < watchers.Count; index++)
            {
                _visionCones.Add(watchers[index].Cone);
            }

            _visionCones.Add(_coreAvatarView.QueryCone());
            return _visionCones;
        }

        public bool IsWatched(Vector2 point)
        {
            IReadOnlyList<VisionCone> cones = QueryVisionCones();
            for (int index = 0; index < cones.Count; index++)
            {
                if (cones[index].CanSee(point, _grid))
                {
                    return true;
                }
            }

            return false;
        }

        private void StartWatching()
        {
            _isWatching = true;
        }

        private void EnlistNewGuards()
        {
            IReadOnlyList<Watcher> watchers = _prepPhase.Watchers;
            for (int index = 0; index < watchers.Count; index++)
            {
                Watcher watcher = watchers[index];
                if (watcher.Kind == ToolKind.Guard && watcher != _prepPhase.RoutingGuard && !IsOnDuty(watcher))
                {
                    _guards.Add(new GuardDuty(watcher, _grid, _guardConfig, _projectiles, _lastKnownPositionPublisher));
                }
            }
        }

        private bool IsOnDuty(Watcher watcher)
        {
            foreach (GuardDuty guard in _guards)
            {
                if (guard.Guard == watcher)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnSpySpawned(SpyAgent spy)
        {
            spy.Reveal(false);
            _spies.Add(spy);
        }

        private void Observe(SpyAgent spy, Vector2 position)
        {
            bool isSeenByCamera = IsSeenByCamera(position);
            bool isSeen = ReportToGuards(spy, position) || isSeenByCamera || IsSeenByAvatar(position);

            if (isSeen != spy.IsSpotted)
            {
                spy.SetSpotted(isSeen, _config.SpottedSpeedMultiplier, _config.StartleDuration,
                    _config.StartleCooldown);
                if (isSeen)
                {
                    OnSpotted(spy, position, isSeenByCamera);
                }
            }

            spy.Reveal(IsRevealed(isSeen, position));
        }

        private bool IsRevealed(bool isSeen, Vector2 position)
        {
            return isSeen || !IsFogOfWarEnabled || _grid.IsRoom(_grid.CellAt(position));
        }

        private bool IsTouchedByGuard(Vector2 position)
        {
            float touchDistance = _guardConfig.TouchDistance * _grid.CellSize;
            foreach (GuardDuty guard in _guards)
            {
                if ((guard.Guard.Position - position).sqrMagnitude <= touchDistance * touchDistance)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnSpotted(SpyAgent spy, Vector2 position, bool isSeenByCamera)
        {
            _lastKnownPositionPublisher.Publish(new LastKnownPositionMessage(spy, position));
            if (isSeenByCamera)
            {
                DispatchNearestGuard(position);
            }
        }

        private bool IsSeenByCamera(Vector2 position)
        {
            foreach (Watcher watcher in _prepPhase.Watchers)
            {
                if (watcher.Kind == ToolKind.Camera && watcher.CanSee(position, _grid))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsSeenByAvatar(Vector2 position)
        {
            return _avatarCone.CanSee(position, _grid);
        }

        private bool ReportToGuards(SpyAgent spy, Vector2 position)
        {
            bool isSeen = false;
            foreach (GuardDuty guard in _guards)
            {
                isSeen |= guard.Watch(spy, position);
            }

            return isSeen;
        }

        private void DispatchNearestGuard(Vector2 lastKnownPosition)
        {
            GuardDuty nearestGuard = null;
            int shortestRoute = int.MaxValue;

            foreach (GuardDuty guard in _guards)
            {
                if (!guard.IsAvailable)
                {
                    continue;
                }

                int routeLength = guard.QueryRouteLength(lastKnownPosition);
                if (routeLength >= 0 && routeLength < shortestRoute)
                {
                    shortestRoute = routeLength;
                    nearestGuard = guard;
                }
            }

            nearestGuard?.Investigate(lastKnownPosition);
        }

        private void RemoveMissingSpies()
        {
            for (int index = _spies.Count - 1; index >= 0; index--)
            {
                SpyAgent spy = _spies[index];
                
                if (spy == null || spy.IsDead || !spy.gameObject.activeInHierarchy)
                {
                    _spies.RemoveAt(index);
                }
            }
        }
    }
}