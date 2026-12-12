using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies.Messages;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Gameplay;
using Cysharp.Threading.Tasks;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpySquadController : IInitializable, ITickable, IDisposable, IPausable
    {
        private const float FollowDistance = 100f;
        private const float ArrivalDistance = 1f;

        private readonly ISubscriber<LevelReadyMessage> _levelReadySubscriber;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;

        private readonly IPublisher<LevelLostMessage> _levelLostPublisher;
        private readonly IPublisher<LevelWonMessage> _levelWonPublisher;

        private readonly LevelBoard _board;
        private readonly LevelGrid _grid;
        private readonly SpyWaveSpawner _waveSpawner;
        private readonly SpyRouteSelector _routeSelector;
        private readonly GameplaySession _gameplaySession;
        private readonly GameplayConfig _config;
        private readonly TargetItem _item;
        private readonly CoreAvatarView _avatar;
        private readonly SurveillanceSystem _surveillanceSystem;

        private IDisposable _levelReadySubscription;
        private IDisposable _startLevelSubscription;

        private CancellationTokenSource _carryCancellation;

        private SpyAgent _carrier;
        private bool _isCarrierEscaping;
        private float _escapeTimeLeft;

        private bool _isBoardValid;
        private bool _isLevelReady;
        private bool _hasStartBeenPressed;
        private bool _hasStarted;
        private bool _isPaused;

        public bool IsAvatarCarrying => _item.Holder == _avatar.transform;

        private bool IsItemLost => _carrier == null && !_item.IsAtHome;

        public SpySquadController(
            ISubscriber<LevelReadyMessage> levelReadySubscriber,
            ISubscriber<StartLevelMessage> startLevelSubscriber,
            IPublisher<LevelLostMessage> levelLostPublisher,
            IPublisher<LevelWonMessage> levelWonPublisher,
            LevelBoard board,
            LevelGrid grid,
            SpyWaveSpawner waveSpawner,
            SpyRouteSelector routeSelector,
            GameplaySession gameplaySession,
            GameplayConfig config,
            TargetItem item,
            CoreAvatarView avatar,
            SurveillanceSystem surveillanceSystem)
        {
            _levelReadySubscriber = levelReadySubscriber;
            _startLevelSubscriber = startLevelSubscriber;
            _levelLostPublisher = levelLostPublisher;
            _levelWonPublisher = levelWonPublisher;
            _board = board;
            _grid = grid;
            _waveSpawner = waveSpawner;
            _routeSelector = routeSelector;
            _gameplaySession = gameplaySession;
            _config = config;
            _item = item;
            _avatar = avatar;
            _surveillanceSystem = surveillanceSystem;
        }

        public void Initialize()
        {
            _isBoardValid = _board.TryBuildRouteGraph(out string error);

            if (!_isBoardValid)
            {
                Debug.LogError($"Spy wave disabled: {error}");
                return;
            }

            _levelReadySubscription = _levelReadySubscriber.Subscribe(_ => OnLevelReady());
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => OnStartLevelPressed());
        }

        public void Dispose()
        {
            _levelReadySubscription?.Dispose();
            _startLevelSubscription?.Dispose();
            _carryCancellation?.Cancel();
            _carryCancellation?.Dispose();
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
            if (!_hasStarted || !_gameplaySession.IsRunning || _isPaused)
            {
                return;
            }

            if (_carrier != null && (_carrier.IsDead || _carrier.IsStunned))
            {
                DropItem();
            }

            if (_isCarrierEscaping)
            {
                _escapeTimeLeft -= Time.deltaTime;
            }

            if (IsAvatarCarrying && _avatar.IsInRoom)
            {
                _item.ReturnHome();
            }

            if (_board.IsInTargetRoom(_board.GetBoardPosition(_item.transform)))
            {
                return;
            }

            _item.Wear(Time.deltaTime);
            if (_item.IsBroken)
            {
                _levelLostPublisher.Publish(new LevelLostMessage());
            }
        }

        public bool TryInteract(Vector2 point)
        {
            float radius = _config.InteractRadius * _config.CellSize;
            if (_isCarrierEscaping && IsWithin(point, _carrier.Position, radius))
            {
                DropItem();
                return true;
            }

            Vector2 itemPosition = _board.GetBoardPosition(_item.transform);
            float reach = _config.ItemPickUpReach * _config.CellSize;
            if (_item.Holder == null &&
                !_item.IsAtHome &&
                IsWithin(point, itemPosition, radius) &&
                IsWithin(_board.GetBoardPosition(_avatar.transform), itemPosition, reach))
            {
                _item.PickUp(_avatar.transform, isDrawnByHolder: false);
                return true;
            }

            return false;
        }

        private void OnLevelReady()
        {
            _isLevelReady = true;
            TryStartWave();
        }

        private void OnStartLevelPressed()
        {
            _hasStartBeenPressed = true;
            TryStartWave();
        }

        private void TryStartWave()
        {
            if (_hasStarted || !_isBoardValid || !_gameplaySession.IsRunning || !_isLevelReady || !_hasStartBeenPressed)
                return;

            _hasStarted = true;
            SpawnWavesAsync(_gameplaySession.Token).Forget();
        }

        private async UniTask SpawnWavesAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _waveSpawner.SpawnWavesAsync(OnSpySpawned, cancellationToken);
                _levelWonPublisher.Publish(new LevelWonMessage());
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void OnSpySpawned(SpyAgent spy)
        {
            int spawnIndex = _board.QuerySpawnIndex(_surveillanceSystem.IsWatched);

            if (!_board.TryGetOutboundRoutes(spawnIndex, spy.MoveSpeed, _config.MaxSpyRoutes,
                    out IReadOnlyList<OutboundRouteCandidate> routes, out string error))
            {
                Debug.LogError($"Unable to route spy '{spy.name}' to the target room: {error}", spy);
                _gameplaySession.Stop();
                return;
            }

            spy.PlaceAt(_board.GetSpawnPosition(spawnIndex));
            OutboundRouteCandidate route = _routeSelector.SelectNext(routes);
            
            RunSpyAsync(spy, route.MovementPositions, _gameplaySession.Token).Forget();
        }

        private async UniTask RunSpyAsync(
            SpyAgent spy,
            IReadOnlyList<Vector2> outboundRoute,
            CancellationToken cancellationToken)
        {
            try
            {
                foreach (Vector2 waypoint in outboundRoute)
                {
                    if (!_item.IsAtHome || spy.IsFleeing)
                    {
                        break;
                    }

                    await spy.MoveToAsync(waypoint, cancellationToken);
                    if (!IsWithin(spy.Position, waypoint, ArrivalDistance))
                    {
                        break;
                    }
                }

                while (!spy.IsDead)
                {
                    if (spy == _carrier)
                    {
                        if (await CarryOutAsync(spy))
                        {
                            Escape(spy);
                            return;
                        }
                    }
                    else if (spy.IsFleeing)
                    {
                        await FleeAsync(spy, cancellationToken);
                    }
                    else if (IsItemLost)
                    {
                        await WanderAsync(spy, cancellationToken);
                    }
                    else
                    {
                        await ChaseItemAsync(spy, cancellationToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async UniTask ChaseItemAsync(SpyAgent spy, CancellationToken cancellationToken)
        {
            Vector2 itemPosition = _board.GetBoardPosition(_item.transform);
            bool isItemLying = _item.Holder == null;

            if (!IsWithin(spy.Position, itemPosition, isItemLying ? ArrivalDistance : FollowDistance))
            {
                await StepTowardAsync(spy, itemPosition, cancellationToken);
                return;
            }

            if (isItemLying && !spy.IsStunned)
            {
                PickUp(spy);
                return;
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
        }

        private async UniTask WanderAsync(SpyAgent spy, CancellationToken cancellationToken)
        {
            Vector2 destination = _board.GetTilePosition(_board.QueryRandomTile());
            while (IsItemLost && !spy.IsFleeing && !IsWithin(spy.Position, destination, ArrivalDistance))
            {
                if (!await StepTowardAsync(spy, destination, cancellationToken))
                {
                    break;
                }
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
        }

        private async UniTask FleeAsync(SpyAgent spy, CancellationToken cancellationToken)
        {
            int stepsLeft = spy.FleeSteps;
            while (stepsLeft-- > 0 && _grid.TryFindFleeStep(spy.Position, spy.Threat, out Vector2 step))
            {
                await spy.MoveToAsync(step, cancellationToken);
            }

            spy.StopFleeing();
        }

        private async UniTask<bool> StepTowardAsync(SpyAgent spy, Vector2 destination,
            CancellationToken cancellationToken)
        {
            WalkableTile spyTile = _board.FindNearestTile(spy.Position);
            WalkableTile destinationTile = _board.FindNearestTile(destination);

            if (spyTile == destinationTile ||
                (_board.IsInTargetRoom(spy.Position) && _board.IsInTargetRoom(destination)))
            {
                await spy.MoveToAsync(destination, cancellationToken);
                return true;
            }

            Vector2 spyTilePosition = _board.GetTilePosition(spyTile);
            if (!IsWithin(spy.Position, spyTilePosition, ArrivalDistance))
            {
                await spy.MoveToAsync(spyTilePosition, cancellationToken);
                return true;
            }

            if (_board.TryGetTilePath(spyTile, destinationTile, null, out IReadOnlyList<WalkableTile> path) &&
                path.Count > 1)
            {
                await spy.MoveToAsync(_board.GetTilePosition(path[1]), cancellationToken);
                return true;
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            return false;
        }

        private async UniTask<bool> CarryOutAsync(SpyAgent spy)
        {
            CancellationToken cancellationToken = _carryCancellation.Token;
            if (!_board.TryGetNearestExitRoute(spy.Position, out IReadOnlyList<Vector2> route, out string error))
            {
                Debug.LogError($"Unable to route spy '{spy.name}' to an entrance: {error}", spy);
                _gameplaySession.Stop();
                return false;
            }

            try
            {
                await spy.MoveAlongAsync(route, cancellationToken);
                _escapeTimeLeft = _config.EscapeWindow;
                _isCarrierEscaping = true;
                await UniTask.WaitUntil(() => _escapeTimeLeft <= 0f, cancellationToken: cancellationToken);
                return true;
            }
            catch (OperationCanceledException) when (_gameplaySession.IsRunning)
            {
                return false;
            }
        }

        private void PickUp(SpyAgent spy)
        {
            _carryCancellation?.Dispose();
            _carryCancellation = CancellationTokenSource.CreateLinkedTokenSource(_gameplaySession.Token);
            _carrier = spy;
            spy.IsCarrying = true;
            spy.StopFleeing();
            _item.PickUp(spy.transform, isDrawnByHolder: true);
        }

        private void DropItem()
        {
            _carryCancellation?.Cancel();
            _carrier.IsCarrying = false;
            _carrier = null;
            _isCarrierEscaping = false;
            _item.Drop();
        }

        private void Escape(SpyAgent spy)
        {
            _carrier = null;
            _isCarrierEscaping = false;
            spy.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(spy.gameObject);
            _levelLostPublisher.Publish(new LevelLostMessage());
        }

        private static bool IsWithin(Vector2 first, Vector2 second, float distance)
        {
            return (first - second).sqrMagnitude <= distance * distance;
        }
    }
}