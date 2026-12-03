using System.Collections.Generic;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class GuardDuty
    {
        private enum GuardMode
        {
            Patrol,
            Investigate,
            Chase,
            Return
        }

        private const float ArrivalDistance = 0.5f;

        private readonly Watcher _guard;
        private readonly LevelGrid _grid;
        private readonly GameplayConfig _config;
        private readonly ProjectileSystem _projectiles;
        private readonly IReadOnlyList<Vector2> _patrolRoute;
        private readonly float _postFacing;
        private readonly List<Vector2Int> _cells = new();
        private readonly List<Vector2> _route = new();

        private GuardMode _mode = GuardMode.Patrol;
        private SpyAgent _chasedSpy;
        private SpyAgent _sightedSpy;
        private Vector2 _sightedPosition;
        private float _sightedDistance = float.PositiveInfinity;
        private float _shotCooldown;
        private Vector2 _lastSeenPosition;
        private Vector2Int _chasedCell;
        private int _routeIndex;
        private int _patrolIndex;
        private int _patrolStep = 1;

        public GuardDuty(Watcher guard, LevelGrid grid, GameplayConfig config, ProjectileSystem projectiles)
        {
            _guard = guard;
            _grid = grid;
            _config = config;
            _projectiles = projectiles;
            _patrolRoute = guard.PatrolRoute;
            _postFacing = guard.Facing;
        }

        public Watcher Guard => _guard;
        public bool IsPatrolling => _mode == GuardMode.Patrol;

        public int QueryRouteLength(Vector2 target)
        {
            return _grid.TryFindPath(_grid.CellAt(_guard.Position), _grid.CellAt(target), _cells) ? _cells.Count : -1;
        }

        public bool Watch(SpyAgent spy, Vector2 position)
        {
            if (!_guard.CanSee(position, _grid))
            {
                return false;
            }

            float distance = ReferenceEquals(spy, _chasedSpy) ? -1f : (position - _guard.Position).sqrMagnitude;
            if (distance < _sightedDistance)
            {
                _sightedDistance = distance;
                _sightedSpy = spy;
                _sightedPosition = position;
            }

            return true;
        }

        public void Investigate(Vector2 target)
        {
            if (!IsPatrolling)
            {
                return;
            }

            StartInvestigation(target);
        }

        public void Tick(float deltaTime)
        {
            bool hasSighting = !float.IsPositiveInfinity(_sightedDistance);
            _sightedDistance = float.PositiveInfinity;
            _shotCooldown = Mathf.Max(0f, _shotCooldown - deltaTime);

            if (hasSighting)
            {
                TryShoot(_sightedSpy, _sightedPosition);
                Chase(_sightedSpy, _sightedPosition, deltaTime);
                return;
            }

            if (_mode == GuardMode.Chase)
            {
                _chasedSpy = null;
                StartInvestigation(_lastSeenPosition);
            }

            if (_mode == GuardMode.Patrol)
            {
                Patrol(deltaTime);
                return;
            }

            if (!FollowRoute(deltaTime))
            {
                return;
            }

            if (_mode == GuardMode.Investigate)
            {
                StartReturn();
                return;
            }

            _mode = GuardMode.Patrol;
        }

        private void Chase(SpyAgent spy, Vector2 position, float deltaTime)
        {
            Vector2Int spyCell = _grid.CellAt(position);
            if (_mode != GuardMode.Chase || !ReferenceEquals(spy, _chasedSpy) || spyCell != _chasedCell)
            {
                SetRoute(position);
                _chasedCell = spyCell;
            }

            _mode = GuardMode.Chase;
            _chasedSpy = spy;
            _lastSeenPosition = position;
            _route[_route.Count - 1] = position;
            FollowRoute(deltaTime);
        }

        private void TryShoot(SpyAgent spy, Vector2 target)
        {
            if (_shotCooldown > 0f || spy.IsDead)
            {
                return;
            }

            _shotCooldown = _config.GuardShotInterval;
            _projectiles.Fire(_guard.Position, target);
        }

        private void StartInvestigation(Vector2 target)
        {
            SetRoute(target);
            _mode = GuardMode.Investigate;
        }

        private void StartReturn()
        {
            _patrolIndex = QueryNearestPatrolIndex();
            SetRoute(_patrolRoute[_patrolIndex]);
            _mode = GuardMode.Return;
        }

        private void Patrol(float deltaTime)
        {
            if (_patrolRoute.Count < 2)
            {
                HoldPost(deltaTime);
                return;
            }

            if (MoveTowards(_patrolRoute[_patrolIndex], deltaTime))
            {
                AdvancePatrol();
            }
        }

        private void AdvancePatrol()
        {
            int nextIndex = _patrolIndex + _patrolStep;
            if (nextIndex < 0 || nextIndex >= _patrolRoute.Count)
            {
                _patrolStep = -_patrolStep;
                nextIndex = _patrolIndex + _patrolStep;
            }

            _patrolIndex = nextIndex;
        }

        private void HoldPost(float deltaTime)
        {
            if (MoveTowards(_patrolRoute[0], deltaTime))
            {
                _guard.MoveTo(_guard.Position,
                    Mathf.MoveTowardsAngle(_guard.Facing, _postFacing, _config.GuardTurnSpeed * deltaTime));
            }
        }

        private bool FollowRoute(float deltaTime)
        {
            if (_routeIndex < _route.Count && MoveTowards(_route[_routeIndex], deltaTime))
            {
                _routeIndex++;
            }

            return _routeIndex >= _route.Count;
        }

        private bool MoveTowards(Vector2 target, float deltaTime)
        {
            Vector2 position = _guard.Position;
            Vector2 offset = target - position;
            if (offset.sqrMagnitude <= ArrivalDistance * ArrivalDistance)
            {
                return true;
            }

            Vector2 next = Vector2.MoveTowards(position, target, _config.GuardSpeed * _grid.CellSize * deltaTime);
            _guard.MoveTo(next, TurnTowards(offset, deltaTime));
            return (target - next).sqrMagnitude <= ArrivalDistance * ArrivalDistance;
        }

        private float TurnTowards(Vector2 direction, float deltaTime)
        {
            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return _guard.Facing;
            }

            float desiredFacing = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            return Mathf.MoveTowardsAngle(_guard.Facing, desiredFacing, _config.GuardTurnSpeed * deltaTime);
        }

        private int QueryNearestPatrolIndex()
        {
            int nearestIndex = 0;
            int shortestRoute = int.MaxValue;
            for (int index = 0; index < _patrolRoute.Count; index++)
            {
                int routeLength = QueryRouteLength(_patrolRoute[index]);
                if (routeLength >= 0 && routeLength < shortestRoute)
                {
                    shortestRoute = routeLength;
                    nearestIndex = index;
                }
            }

            return nearestIndex;
        }

        private void SetRoute(Vector2 target)
        {
            _route.Clear();
            _routeIndex = 0;
            if (_grid.TryFindPath(_grid.CellAt(_guard.Position), _grid.CellAt(target), _cells))
            {
                for (int index = 1; index < _cells.Count; index++)
                {
                    _route.Add(_grid.CenterOf(_cells[index]));
                }
            }

            _route.Add(target);
        }
    }
}