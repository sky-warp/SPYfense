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
        private readonly Vector2 _patrolStart;
        private readonly Vector2 _patrolEnd;
        private readonly List<Vector2Int> _cells = new();
        private readonly List<Vector2> _route = new();

        private Vector2 _lastSeenSpy;
        private int _routeIndex;
        private bool _isReturning;
        private bool _isPatrollingToEnd = true;

        public GuardDuty(Watcher guard, LevelGrid grid, GameplayConfig config)
        {
            _guard = guard;
            _grid = grid;
            _config = config;
            _post = guard.Position;

            Vector2Int axis = ToAxis(guard.Facing);
            Vector2 halfExtents = guard.Footprint.size * 0.5f;
            _patrolEnd = QueryPatrolLimit(axis, halfExtents);
            _patrolStart = QueryPatrolLimit(-axis, halfExtents);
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

            Vector2 patrolTarget = _isPatrollingToEnd ? _patrolEnd : _patrolStart;
            if (MoveTowards(patrolTarget, deltaTime))
            {
                _isPatrollingToEnd = !_isPatrollingToEnd;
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
                _isPatrollingToEnd = true;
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

        private Vector2 QueryPatrolLimit(Vector2Int axis, Vector2 halfExtents)
        {
            Vector2 lastCenter = _grid.CenterOf(_grid.QueryFloorRunEnd(_grid.CellAt(_post), axis));
            float halfAlongAxis = axis.x != 0 ? halfExtents.x : halfExtents.y;
            float reach = Mathf.Max(0f, _grid.CellSize * 0.5f - halfAlongAxis);
            Vector2 limit = _post;

            if (axis.x != 0)
            {
                limit.x = lastCenter.x + axis.x * reach;
            }
            else
            {
                limit.y = lastCenter.y + axis.y * reach;
            }

            return limit;
        }

        private static Vector2Int ToAxis(float facing)
        {
            float radians = facing * Mathf.Deg2Rad;
            float x = Mathf.Cos(radians);
            float y = Mathf.Sin(radians);
            return Mathf.Abs(x) >= Mathf.Abs(y) ? new Vector2Int(x >= 0f ? 1 : -1, 0) : new Vector2Int(0, y >= 0f ? 1 : -1);
        }
    }
}
