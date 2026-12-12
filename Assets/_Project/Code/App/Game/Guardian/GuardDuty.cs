using System.Collections.Generic;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.Guardian
{
    public sealed class GuardDuty
    {
        private enum GuardMode
        {
            Patrol,
            Chase,
            Aim,
            Return
        }

        private const float ArrivalDistance = 0.5f;

        private readonly Watcher _guard;
        private readonly LevelGrid _grid;
        private readonly GuardConfig _config;
        private readonly ProjectileSystem _projectiles;
        private readonly IReadOnlyList<Vector2> _patrolRoute;

        private readonly List<Vector2Int> _cells = new();
        private readonly List<Vector2> _route = new();

        private GuardMode _mode = GuardMode.Patrol;

        private SpyAgent _targetSpy;
        private SpyAgent _sightedSpy;

        private Vector2 _sightedPosition;
        private Vector2 _lastSeenPosition;
        private Vector2Int _chaseCell;

        private float _sightedDistance = float.PositiveInfinity;
        private float _shotCooldown;
        private readonly float _postFacing;

        private int _routeIndex;
        private int _patrolIndex;
        private int _patrolStep = 1;

        public Watcher Guard => _guard;
        public bool IsAvailable => !_guard.IsDisabled && (_mode == GuardMode.Patrol || _mode == GuardMode.Return);

        public GuardDuty(
            Watcher guard,
            LevelGrid grid,
            GuardConfig config,
            ProjectileSystem projectiles)
        {
            _guard = guard;
            _grid = grid;
            _config = config;
            _projectiles = projectiles;
            _patrolRoute = guard.PatrolRoute;
            _postFacing = guard.Facing;
            _guard.PatrolRouteChanged += StartReturn;
        }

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

            float distance = ReferenceEquals(spy, _targetSpy) ? -1f : (position - _guard.Position).sqrMagnitude;
            
            if (distance < _sightedDistance)
            {
                _sightedDistance = distance;
                _sightedSpy = spy;
                _sightedPosition = position;
            }

            return true;
        }

        public void Chase(SpyAgent spy, Vector2 position)
        {
            if (!IsAvailable)
            {
                return;
            }

            StartChase(spy, position);
        }

        public void Track(SpyAgent spy, Vector2 position)
        {
            if (_mode == GuardMode.Chase &&
                ReferenceEquals(spy, _targetSpy) &&
                _grid.CellAt(position) != _chaseCell)
            {
                ChaseTo(position);
            }
        }

        public void KnockOut(float duration)
        {
            _guard.Disable(duration);
            _sightedDistance = float.PositiveInfinity;
            StartReturn();
        }

        public void Tick(float deltaTime)
        {
            if (_guard.IsDisabled)
            {
                _guard.Recover(deltaTime);
                return;
            }

            bool hasSighting = !float.IsPositiveInfinity(_sightedDistance);
            _sightedDistance = float.PositiveInfinity;
            _shotCooldown = Mathf.Max(0f, _shotCooldown - deltaTime);

            if (hasSighting)
            {
                Aim(_sightedSpy, _sightedPosition, deltaTime);
                return;
            }

            if (_mode == GuardMode.Aim)
            {
                LoseTarget();
            }

            if (_mode == GuardMode.Chase && _targetSpy.IsDead)
            {
                StartReturn();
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

            if (_mode == GuardMode.Chase)
            {
                StartReturn();
                return;
            }

            _mode = GuardMode.Patrol;
        }

        private void Aim(SpyAgent spy, Vector2 position, float deltaTime)
        {
            _mode = GuardMode.Aim;
            _targetSpy = spy;
            _lastSeenPosition = position;
            _guard.MoveTo(_guard.Position, TurnTowards(position - _guard.Position, deltaTime));
            TryShoot(spy, position);
        }

        private void LoseTarget()
        {
            if (_targetSpy.IsDead)
            {
                StartReturn();
                return;
            }

            StartChase(_targetSpy, _lastSeenPosition);
        }

        private void TryShoot(SpyAgent spy, Vector2 target)
        {
            if (_shotCooldown > 0f || spy.IsDead)
            {
                return;
            }

            _shotCooldown = _config.ShotInterval;
            _projectiles.Fire(_guard.Position, target);
        }

        private void StartChase(SpyAgent spy, Vector2 position)
        {
            _targetSpy = spy;
            _mode = GuardMode.Chase;
            ChaseTo(position);
        }

        private void ChaseTo(Vector2 position)
        {
            _chaseCell = _grid.CellAt(position);
            SetRoute(position);
        }

        private void StartReturn()
        {
            _targetSpy = null;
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
                    Mathf.MoveTowardsAngle(_guard.Facing, _postFacing, _config.TurnSpeed * deltaTime));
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

            Vector2 next = Vector2.MoveTowards(position, target, _config.Speed * _grid.CellSize * deltaTime);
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
            return Mathf.MoveTowardsAngle(_guard.Facing, desiredFacing, _config.TurnSpeed * deltaTime);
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