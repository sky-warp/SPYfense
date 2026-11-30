using System;
using System.Collections.Generic;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class SurveillanceSystem : IInitializable, ITickable, IDisposable
    {
        private readonly PrepPhase _prepPhase;
        private readonly LevelGrid _grid;
        private readonly LevelView _levelView;
        private readonly GameplayConfig _config;
        private readonly SpyWaveSpawner _spyWaveSpawner;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;
        private readonly IPublisher<SpySpottedMessage> _spySpottedPublisher;
        private readonly List<SpyAgent> _spies = new();
        private readonly List<GuardDuty> _guards = new();
        private readonly List<Vector2> _guardTargets = new();
        private readonly List<float> _guardTargetDistances = new();

        private IDisposable _startLevelSubscription;
        private bool _isWatching;
        private bool _isFogOfWarDisabled;

        public SurveillanceSystem(
            PrepPhase prepPhase,
            LevelGrid grid,
            LevelView levelView,
            GameplayConfig config,
            SpyWaveSpawner spyWaveSpawner,
            ISubscriber<StartLevelMessage> startLevelSubscriber,
            IPublisher<SpySpottedMessage> spySpottedPublisher)
        {
            _prepPhase = prepPhase;
            _grid = grid;
            _levelView = levelView;
            _config = config;
            _spyWaveSpawner = spyWaveSpawner;
            _startLevelSubscriber = startLevelSubscriber;
            _spySpottedPublisher = spySpottedPublisher;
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

        public void Tick()
        {
            if (!_isWatching)
            {
                return;
            }

            RemoveMissingSpies();
            for (int index = 0; index < _guards.Count; index++)
            {
                _guardTargetDistances[index] = float.PositiveInfinity;
            }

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

            float deltaTime = Time.deltaTime;
            for (int index = 0; index < _guards.Count; index++)
            {
                bool hasTarget = !float.IsPositiveInfinity(_guardTargetDistances[index]);
                _guards[index].Tick(deltaTime, hasTarget, _guardTargets[index]);
            }
        }

        public void ToggleFogOfWar()
        {
            _isFogOfWarDisabled = !_isFogOfWarDisabled;
        }

        private void StartWatching()
        {
            foreach (Watcher watcher in _prepPhase.Watchers)
            {
                if (watcher.Kind == ToolKind.Guard)
                {
                    _guards.Add(new GuardDuty(watcher, _grid, _config));
                    _guardTargets.Add(watcher.Position);
                    _guardTargetDistances.Add(float.PositiveInfinity);
                }
            }

            _isWatching = true;
        }

        private void OnSpySpawned(SpyAgent spy)
        {
            spy.Reveal(false);
            _spies.Add(spy);
        }

        private void Observe(SpyAgent spy, Vector2 position)
        {
            bool isSeenByCamera = IsSeenByCamera(position);
            bool isSeen = TrackGuardSightings(position) || isSeenByCamera;

            if (isSeen != spy.IsSpotted)
            {
                spy.SetSpotted(isSeen, _config.SpottedSpeedMultiplier);
                if (isSeen)
                {
                    OnSpotted(position, isSeenByCamera);
                }
            }

            spy.Reveal(isSeen || _isFogOfWarDisabled || _grid.IsRoom(_grid.CellAt(position)));
        }

        private bool IsTouchedByGuard(Vector2 position)
        {
            float touchDistance = _config.GuardTouchDistance * _grid.CellSize;
            foreach (GuardDuty guard in _guards)
            {
                if ((guard.Guard.Position - position).sqrMagnitude <= touchDistance * touchDistance)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnSpotted(Vector2 position, bool isSeenByCamera)
        {
            _spySpottedPublisher.Publish(new SpySpottedMessage(position));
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

        private bool TrackGuardSightings(Vector2 position)
        {
            bool isSeen = false;
            for (int index = 0; index < _guards.Count; index++)
            {
                Watcher guard = _guards[index].Guard;
                if (!guard.CanSee(position, _grid))
                {
                    continue;
                }

                isSeen = true;
                float distance = (position - guard.Position).sqrMagnitude;
                if (distance < _guardTargetDistances[index])
                {
                    _guardTargetDistances[index] = distance;
                    _guardTargets[index] = position;
                }
            }

            return isSeen;
        }

        private void DispatchNearestGuard(Vector2 lastKnownPosition)
        {
            GuardDuty nearestGuard = null;
            int shortestRoute = int.MaxValue;

            foreach (GuardDuty guard in _guards)
            {
                if (guard.IsChasing)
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
                if (spy == null || !spy.gameObject.activeInHierarchy)
                {
                    _spies.RemoveAt(index);
                }
            }
        }
    }
}
