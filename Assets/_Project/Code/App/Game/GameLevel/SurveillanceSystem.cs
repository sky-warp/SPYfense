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
        private readonly SpyAbilities _spyAbilities;
        private readonly TargetItem _item;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;
        private readonly IPublisher<LastKnownPositionMessage> _lastKnownPositionPublisher;
        private readonly List<SpyAgent> _spies = new();
        private readonly List<GuardDuty> _guards = new();
        private readonly List<VisionCone> _visionCones = new();

        private IDisposable _startLevelSubscription;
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
            SpyAbilities spyAbilities,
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
            _spyAbilities = spyAbilities;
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
            foreach (SpyAgent spy in _spies)
            {
                Vector2 position = _levelView.ToLocal(spy.transform.position);
                if (IsTouchedByGuard(position))
                {
                    spy.Kill();
                    continue;
                }

                Observe(spy, position, QueryVisionCones());
            }

            Vector2 itemPosition = _levelView.ToLocal(_item.transform.position);
            _item.Reveal(IsRevealed(IsWatched(itemPosition), itemPosition));

            float deltaTime = Time.deltaTime;
            RecoverWatchers(deltaTime);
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
                if (!watchers[index].IsDisabled)
                {
                    _visionCones.Add(watchers[index].Cone);
                }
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
                    _guards.Add(new GuardDuty(watcher, _grid, _guardConfig, _projectiles));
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

        private void Observe(SpyAgent spy, Vector2 position, IReadOnlyList<VisionCone> cones)
        {
            bool isSeen = TryFindNearestViewer(cones, position, out Vector2 viewer);
            ReportToGuards(spy, position, isSeen);

            if (isSeen)
            {
                ReportToCameras(spy, position);
                spy.MarkSeen(position, viewer, _config.LostSightDelay);
            }

            bool isSpotted = isSeen || spy.IsInSight;
            if (isSpotted != spy.IsSpotted)
            {
                spy.SetSpotted(isSpotted, IsWatched(position), _config.SpottedSpeedMultiplier,
                    _config.StartleDuration, _config.StartleCooldown);
                OnSpottedChanged(spy, isSpotted);
            }

            spy.Reveal(IsRevealed(isSpotted, position));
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
                if (!guard.Guard.IsDisabled &&
                    (guard.Guard.Position - position).sqrMagnitude <= touchDistance * touchDistance)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnSpottedChanged(SpyAgent spy, bool isSpotted)
        {
            if (isSpotted)
            {
                DispatchNearestGuard(spy, spy.LastSeenPosition);
                return;
            }

            _lastKnownPositionPublisher.Publish(new LastKnownPositionMessage(spy, spy.LastSeenPosition));
        }

        private bool TryFindNearestViewer(IReadOnlyList<VisionCone> cones, Vector2 position, out Vector2 viewer)
        {
            viewer = position;
            float nearestDistance = float.PositiveInfinity;
            for (int index = 0; index < cones.Count; index++)
            {
                VisionCone cone = cones[index];
                float distance = (cone.Origin - position).sqrMagnitude;
                if (distance < nearestDistance && cone.CanSee(position, _grid))
                {
                    nearestDistance = distance;
                    viewer = cone.Origin;
                }
            }

            return !float.IsPositiveInfinity(nearestDistance);
        }

        private void ReportToGuards(SpyAgent spy, Vector2 position, bool isSeen)
        {
            foreach (GuardDuty guard in _guards)
            {
                if (guard.Watch(spy, position))
                {
                    _spyAbilities.ReactToGuard(spy, guard);
                }

                if (isSeen)
                {
                    guard.Track(spy, position);
                }
            }
        }

        private void ReportToCameras(SpyAgent spy, Vector2 position)
        {
            IReadOnlyList<Watcher> watchers = _prepPhase.Watchers;
            for (int index = 0; index < watchers.Count; index++)
            {
                Watcher watcher = watchers[index];
                if (watcher.Kind == ToolKind.Camera && watcher.CanSee(position, _grid))
                {
                    _spyAbilities.ReactToCamera(spy, watcher);
                }
            }
        }

        private void RecoverWatchers(float deltaTime)
        {
            IReadOnlyList<Watcher> watchers = _prepPhase.Watchers;
            for (int index = 0; index < watchers.Count; index++)
            {
                watchers[index].Recover(deltaTime);
            }
        }

        private void DispatchNearestGuard(SpyAgent spy, Vector2 position)
        {
            GuardDuty nearestGuard = null;
            int shortestRoute = int.MaxValue;

            foreach (GuardDuty guard in _guards)
            {
                if (!guard.IsAvailable)
                {
                    continue;
                }

                int routeLength = guard.QueryRouteLength(position);
                if (routeLength >= 0 && routeLength < shortestRoute)
                {
                    shortestRoute = routeLength;
                    nearestGuard = guard;
                }
            }

            nearestGuard?.Chase(spy, position);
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