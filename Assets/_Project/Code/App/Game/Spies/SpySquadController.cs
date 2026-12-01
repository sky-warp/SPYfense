using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Spies;
using Cysharp.Threading.Tasks;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpySquadController : IInitializable, IDisposable
    {
        private const float FollowDistance = 100f;

        private readonly ISubscriber<LevelReadyMessage> _levelReadySubscriber;
        private readonly ISubscriber<StartLevelMessage> _startLevelSubscriber;

        private readonly IPublisher<SpyEscapedMessage> _spyEscapedPublisher;

        private readonly LevelBoard _board;
        private readonly SpyWaveSpawner _waveSpawner;
        private readonly SpyRouteSelector _routeSelector;
        private readonly SpySpawnConfig _spawnConfig;
        private readonly GameplaySession _gameplaySession;

        private IReadOnlyList<OutboundRouteCandidate> _outboundRoutes;
        private readonly List<SpyAgent> _spies = new();
        private readonly HashSet<SpyAgent> _escapedSpies = new();

        private IDisposable _levelReadySubscription;
        private IDisposable _startLevelSubscription;

        private CancellationTokenSource _outboundCancellation;

        private EntrancePoint _selectedExit;
        private SpyAgent _leader;

        private bool _isBoardValid;
        private bool _isLevelReady;
        private bool _hasStartBeenPressed;
        private bool _hasStarted;

        public SpySquadController(
            ISubscriber<LevelReadyMessage> levelReadySubscriber,
            ISubscriber<StartLevelMessage> startLevelSubscriber,
            IPublisher<SpyEscapedMessage> spyEscapedPublisher,
            LevelBoard board,
            SpyWaveSpawner waveSpawner,
            SpyRouteSelector routeSelector,
            SpySpawnConfig spawnConfig,
            GameplaySession gameplaySession)
        {
            _levelReadySubscriber = levelReadySubscriber;
            _startLevelSubscriber = startLevelSubscriber;
            _spyEscapedPublisher = spyEscapedPublisher;
            _board = board;
            _waveSpawner = waveSpawner;
            _routeSelector = routeSelector;
            _spawnConfig = spawnConfig;
            _gameplaySession = gameplaySession;
        }

        public void Initialize()
        {
            _isBoardValid = _board.TryBuildRouteGraph(out string error);
            
            if (!_isBoardValid)
            {
                Debug.LogError($"Spy wave disabled: {error}");
                return;
            }

            if (!_board.TryGetOutboundRoutes(_spawnConfig.SpyConfig.MoveSpeed, out _outboundRoutes, out error))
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
            _outboundCancellation?.Cancel();
            _outboundCancellation?.Dispose();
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
            _outboundCancellation = CancellationTokenSource.CreateLinkedTokenSource(_gameplaySession.Token);
            SpawnWaveAsync(_gameplaySession.Token).Forget();
        }

        private async UniTask SpawnWaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _waveSpawner.SpawnWaveAsync(OnSpySpawned, cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void OnSpySpawned(SpyAgent spy)
        {
            _spies.Add(spy);

            if (_leader == null)
            {
                OutboundRouteCandidate route = _routeSelector.SelectNext(_outboundRoutes);
                MoveToTargetAsync(spy, route.MovementPositions, _outboundCancellation.Token).Forget();
            }
            else
                EscortLeaderAsync(spy, _leader, _gameplaySession.Token).Forget();
        }

        private async UniTask MoveToTargetAsync(
            SpyAgent spy,
            IReadOnlyList<Vector2> route,
            CancellationToken cancellationToken)
        {
            try
            {
                await spy.MoveAlongAsync(route, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                if (_gameplaySession.IsRunning && _leader != null && spy != _leader)
                    await EscortLeaderAsync(spy, _leader, _gameplaySession.Token);
                
                return;
            }

            if (!_gameplaySession.IsRunning)
                return;

            if (_leader == null)
                StartLeaderReturn(spy);

            if (_leader != null && spy != _leader)
                await EscortLeaderAsync(spy, _leader, _gameplaySession.Token);
        }

        private void StartLeaderReturn(SpyAgent firstArrivedSpy)
        {
            _leader = FindEarliestSpyAtTarget(firstArrivedSpy);
            
            if (!_board.TryGetNearestExitRoute(out _selectedExit, out IReadOnlyList<Vector2> route, out string error))
            {
                Debug.LogError($"Unable to route spy from TargetRoom to an entrance: {error}");
                _gameplaySession.Stop();
                return;
            }

            _outboundCancellation.Cancel();
            
            EscapeThroughEntranceAsync(_leader, route, _gameplaySession.Token).Forget();
        }

        private async UniTask EscortLeaderAsync(SpyAgent spy, SpyAgent leader, CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested && leader != null && !_escapedSpies.Contains(leader))
                {
                    WalkableTile spyTile = _board.FindNearestTile(spy.Position);
                    WalkableTile leaderTile = _board.FindNearestTile(leader.Position);
                    
                    if (spyTile == null || leaderTile == null)
                        return;

                    if (Vector2.Distance(spy.Position, leader.Position) <= FollowDistance)
                        break;

                    if (!_board.TryGetTilePath(
                            spyTile,
                            leaderTile,
                            _board.TargetRoom.AccessTiles,
                            out IReadOnlyList<WalkableTile> route) || route.Count < 2)
                    {
                        await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                        continue;
                    }

                    await spy.MoveToAsync(_board.GetTilePosition(route[1]), cancellationToken);
                }

                if (cancellationToken.IsCancellationRequested || _selectedExit == null || leader == null)
                    return;

                int escortOrder = Math.Max(1, _spies.IndexOf(spy));
                
                float spacingDelay = FollowDistance / _spawnConfig.SpyConfig.MoveSpeed * escortOrder;
                
                if (spacingDelay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(spacingDelay), cancellationToken: cancellationToken);

                WalkableTile currentTile = _board.FindNearestTile(spy.Position);
                
                if (currentTile == null || !_board.TryGetExitRoute(
                        spy.Position,
                        currentTile,
                        _selectedExit,
                        _board.TargetRoom.AccessTiles,
                        out IReadOnlyList<Vector2> returnRoute))
                {
                    Debug.LogError($"Unable to route escort spy '{spy.name}' to the selected entrance.", spy);
                    return;
                }

                await EscapeThroughEntranceAsync(spy, returnRoute, cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private SpyAgent FindEarliestSpyAtTarget(SpyAgent fallback)
        {
            Vector2 targetPosition = _board.GetBoardPosition(_board.TargetRoom.RectTransform);
            
            SpyAgent earliestArrivedSpy = fallback;

            foreach (SpyAgent candidate in _spies)
            {
                if (candidate == null || candidate.IsDead || (candidate.Position - targetPosition).sqrMagnitude > 1f)
                    continue;

                if (earliestArrivedSpy == null || candidate.SpawnOrder < earliestArrivedSpy.SpawnOrder)
                    earliestArrivedSpy = candidate;
            }

            return earliestArrivedSpy;
        }

        private async UniTask EscapeThroughEntranceAsync(
            SpyAgent spy,
            IReadOnlyList<Vector2> route,
            CancellationToken cancellationToken)
        {
            try
            {
                await spy.MoveAlongAsync(route, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!_gameplaySession.IsRunning)
                return;

            if (!_escapedSpies.Add(spy))
                return;

            spy.gameObject.SetActive(false);
            
            UnityEngine.Object.Destroy(spy.gameObject);
            
            _spyEscapedPublisher.Publish(new SpyEscapedMessage());
        }
    }
}