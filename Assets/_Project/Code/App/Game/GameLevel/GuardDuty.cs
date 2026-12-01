using System.Collections.Generic;
using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class GuardDuty
    {
        private const float ArrivalDistance = 0.5f;

        private readonly Watcher _guard;
        private readonly LevelGrid _grid;
        private readonly GameplayConfig _config;
        private readonly Vector2 _post;
        private readonly float _postFacing;
        private readonly IReadOnlyList<Vector2> _patrolRoute;
        private readonly List<Vector2Int> _cells = new();
        private readonly List<Vector2> _route = new();

        private Vector2 _lastSeenSpy;
        private int _routeIndex;
        private int _patrolIndex;
        private int _patrolStep = 1;
        private bool _isReturning;

        public GuardDuty(Watcher guard, LevelGrid grid, GameplayConfig config)
        {
            _guard = guard;
            _grid = grid;
            _config = config;
            _post = guard.Position;
            _postFacing = guard.Facing;
            _patrolRoute = guard.PatrolRoute;
        }

        public Watcher Guard => _guard;
        public bool IsChasing { get; private set; }

        public int QueryRouteLength(Vector2 target)
        {
            return _grid.TryFindPath(_grid.CellAt(_guard.Position), _grid.CellAt(target), _cells) ? _cells.Count : -1;
        }

        public void Investigate(Vector2 target)
        {
            if (BuildRoute(target))
            {
                _isReturning = false;
                return;
            }

            _isReturning = BuildRoute(_post);
        }

        public void Tick(float deltaTime, bool hasTarget, Vector2 target)
        {
            if (hasTarget)
            {
                IsChasing = true;
                _lastSeenSpy = target;
                MoveTowards(target, deltaTime);
                return;
            }

            if (IsChasing)
            {
                IsChasing = false;
                Investigate(_lastSeenSpy);
            }

            if (_routeIndex < _route.Count)
            {
                FollowRoute(deltaTime);
                return;
            }

            Patrol(deltaTime);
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
            if (MoveTowards(_post, deltaTime))
            {
                _guard.MoveTo(_guard.Position, Mathf.MoveTowardsAngle(_guard.Facing, _postFacing, _config.GuardTurnSpeed * deltaTime));
            }
        }

        private void FollowRoute(float deltaTime)
        {
            if (MoveTowards(_route[_routeIndex], deltaTime))
            {
                _routeIndex++;
            }

            if (_routeIndex < _route.Count)
            {
                return;
            }

            if (_isReturning)
            {
                _isReturning = false;
                _patrolIndex = 0;
                _patrolStep = 1;
                return;
            }

            _isReturning = BuildRoute(_post);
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

        private bool BuildRoute(Vector2 target)
        {
            if (!_grid.TryFindPath(_grid.CellAt(_guard.Position), _grid.CellAt(target), _cells))
            {
                return false;
            }

            _route.Clear();
            for (int index = 1; index < _cells.Count; index++)
            {
                _route.Add(_grid.CenterOf(_cells[index]));
            }

            _route.Add(target);
            _routeIndex = 0;
            return true;
        }
    }
}
