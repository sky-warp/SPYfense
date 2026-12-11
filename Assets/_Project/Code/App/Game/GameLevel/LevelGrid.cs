using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelGrid
    {
        private const float MaxStepInCells = 0.45f;

        private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private readonly HashSet<Vector2Int> _floorCells = new();
        private readonly HashSet<Vector2Int> _roomCells = new();
        private readonly Queue<Vector2Int> _frontier = new();
        private readonly Dictionary<Vector2Int, Vector2Int> _cameFrom = new();
        private readonly Vector2 _gridOrigin;

        public float CellSize { get; }
        public Rect RoomRect { get; }

        public LevelGrid(float cellSize, IReadOnlyList<Vector2> floorCenters, Rect roomRect)
        {
            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), cellSize, "Cell size must be positive.");
            }

            CellSize = cellSize;
            _gridOrigin = QueryGridOrigin(floorCenters, cellSize);
            AddRoomCells(roomRect);
            RoomRect = QueryRoomBounds();

            foreach (Vector2 center in floorCenters)
            {
                Vector2Int cell = CellAt(center);
                if (!_roomCells.Contains(cell))
                {
                    _floorCells.Add(cell);
                }
            }
        }

        public Vector2Int CellAt(Vector2 point)
        {
            Vector2 gridPoint = point - _gridOrigin;
            return new Vector2Int(Mathf.FloorToInt(gridPoint.x / CellSize + 0.5f), Mathf.FloorToInt(gridPoint.y / CellSize + 0.5f));
        }

        public Vector2 CenterOf(Vector2Int cell)
        {
            return _gridOrigin + new Vector2(cell.x * CellSize, cell.y * CellSize);
        }

        public Rect RectOf(Vector2Int cell)
        {
            Vector2 size = new(CellSize, CellSize);
            return new Rect(CenterOf(cell) - size * 0.5f, size);
        }

        public bool IsFloor(Vector2Int cell)
        {
            return _floorCells.Contains(cell);
        }

        public bool IsRoom(Vector2Int cell)
        {
            return _roomCells.Contains(cell);
        }

        public bool IsWalkable(Vector2Int cell)
        {
            return _floorCells.Contains(cell) || _roomCells.Contains(cell);
        }

        public bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            float distance = Vector2.Distance(from, to);
            return IsWalkable(CellAt(to)) && QuerySightDistance(from, (to - from).normalized, distance) >= distance;
        }

        public float QuerySightDistance(Vector2 origin, Vector2 direction, float maxDistance)
        {
            Vector2Int cell = CellAt(origin);
            Vector2Int step = new(direction.x >= 0f ? 1 : -1, direction.y >= 0f ? 1 : -1);
            float nextX = QueryBoundaryDistance(origin.x - _gridOrigin.x, cell.x, step.x, direction.x);
            float nextY = QueryBoundaryDistance(origin.y - _gridOrigin.y, cell.y, step.y, direction.y);
            float cellCrossX = QueryCellCrossDistance(direction.x);
            float cellCrossY = QueryCellCrossDistance(direction.y);

            while (true)
            {
                float travelled;
                if (nextX < nextY)
                {
                    travelled = nextX;
                    cell.x += step.x;
                    nextX += cellCrossX;
                }
                else
                {
                    travelled = nextY;
                    cell.y += step.y;
                    nextY += cellCrossY;
                }

                if (travelled >= maxDistance)
                {
                    return maxDistance;
                }

                if (!IsWalkable(cell))
                {
                    return travelled;
                }
            }
        }

        public bool TryFindPath(Vector2Int start, Vector2Int goal, List<Vector2Int> path)
        {
            return TryFindPath(start, goal, path, true);
        }

        public bool TryFindFloorPath(Vector2Int start, Vector2Int goal, List<Vector2Int> path)
        {
            return TryFindPath(start, goal, path, false);
        }

        public bool TryFindFleeStep(Vector2 from, Vector2 threat, out Vector2 step)
        {
            step = from;
            Vector2Int cell = CellAt(from);
            if (!IsFloor(cell))
            {
                return false;
            }

            float farthestDistance = (CenterOf(cell) - threat).sqrMagnitude;
            bool isFound = false;
            foreach (Vector2Int direction in Directions)
            {
                Vector2Int next = cell + direction;
                float distance = (CenterOf(next) - threat).sqrMagnitude;
                if (distance > farthestDistance && IsFloor(next))
                {
                    farthestDistance = distance;
                    step = CenterOf(next);
                    isFound = true;
                }
            }

            return isFound;
        }

        public float QueryCorridorFacing(Vector2Int cell, float facing)
        {
            float corridorFacing = facing;
            float smallestDelta = float.PositiveInfinity;
            foreach (Vector2Int direction in Directions)
            {
                float directionFacing = AngleOf(direction);
                float delta = Mathf.Abs(Mathf.DeltaAngle(facing, directionFacing));
                if (IsFloor(cell + direction) && delta < smallestDelta)
                {
                    smallestDelta = delta;
                    corridorFacing = directionFacing;
                }
            }

            return corridorFacing;
        }

        public bool TryFindWallEdge(Vector2 point, float maxDistance, out Vector2 position, out Vector2 inward)
        {
            Vector2Int origin = CellAt(point);
            float bestDistance = float.PositiveInfinity;
            position = point;
            inward = Vector2.zero;

            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    Vector2Int cell = new(origin.x + x, origin.y + y);
                    if (!IsFloor(cell))
                    {
                        continue;
                    }

                    foreach (Vector2Int direction in Directions)
                    {
                        if (IsWalkable(cell + direction))
                        {
                            continue;
                        }

                        Vector2 edgePoint = ClosestPointOnEdge(cell, direction, point);
                        float distance = Vector2.Distance(point, edgePoint);
                        if (distance > maxDistance || distance >= bestDistance)
                        {
                            continue;
                        }

                        bestDistance = distance;
                        position = edgePoint;
                        inward = -(Vector2)direction;
                    }
                }
            }

            return bestDistance <= maxDistance;
        }

        public bool IsAreaWalkable(Vector2 center, Vector2 halfExtents)
        {
            Vector2Int min = CellAt(center - halfExtents);
            Vector2Int max = CellAt(center + halfExtents);

            return IsWalkable(min) &&
                   IsWalkable(max) &&
                   IsWalkable(new Vector2Int(min.x, max.y)) &&
                   IsWalkable(new Vector2Int(max.x, min.y));
        }

        public Vector2 QueryLanding(Vector2 origin, Vector2 scatter, Vector2 halfExtents)
        {
            Vector2 landing = origin + scatter;
            return IsAreaWalkable(landing, halfExtents) ? landing : CenterOf(CellAt(origin));
        }

        public Vector2 Slide(Vector2 from, Vector2 to, Vector2 halfExtents)
        {
            Vector2 delta = to - from;
            int stepCount = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / (CellSize * MaxStepInCells)));
            Vector2 step = delta / stepCount;
            Vector2 position = from;

            for (int stepIndex = 0; stepIndex < stepCount; stepIndex++)
            {
                Vector2 movedAlongX = new(position.x + step.x, position.y);
                
                if (IsAreaWalkable(movedAlongX, halfExtents))
                {
                    position = movedAlongX;
                }

                Vector2 movedAlongY = new(position.x, position.y + step.y);
                
                if (IsAreaWalkable(movedAlongY, halfExtents))
                {
                    position = movedAlongY;
                }
            }

            return position;
        }

        private bool TryFindPath(Vector2Int start, Vector2Int goal, List<Vector2Int> path, bool canCrossRoom)
        {
            path.Clear();
            if (!IsPassable(start, canCrossRoom) || !IsPassable(goal, canCrossRoom))
            {
                return false;
            }

            _frontier.Clear();
            _cameFrom.Clear();
            _frontier.Enqueue(start);
            _cameFrom[start] = start;

            while (_frontier.Count > 0 && !_cameFrom.ContainsKey(goal))
            {
                Vector2Int current = _frontier.Dequeue();
                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = current + direction;
                    if (IsPassable(next, canCrossRoom) && !_cameFrom.ContainsKey(next))
                    {
                        _cameFrom[next] = current;
                        _frontier.Enqueue(next);
                    }
                }
            }

            if (!_cameFrom.ContainsKey(goal))
            {
                return false;
            }

            for (Vector2Int cell = goal; cell != start; cell = _cameFrom[cell])
            {
                path.Add(cell);
            }

            path.Add(start);
            path.Reverse();
            return true;
        }

        private float QueryBoundaryDistance(float origin, int cell, int step, float direction)
        {
            if (direction == 0f)
            {
                return float.PositiveInfinity;
            }

            return ((cell + 0.5f * step) * CellSize - origin) / direction;
        }

        private float QueryCellCrossDistance(float direction)
        {
            return direction == 0f ? float.PositiveInfinity : CellSize / Mathf.Abs(direction);
        }

        private bool IsPassable(Vector2Int cell, bool canCrossRoom)
        {
            return canCrossRoom ? IsWalkable(cell) : IsFloor(cell);
        }

        private void AddRoomCells(Rect roomRect)
        {
            Vector2 halfCell = new(CellSize * 0.5f, CellSize * 0.5f);
            Vector2Int first = CellAt(roomRect.min + halfCell);
            Vector2Int last = CellAt(roomRect.max - halfCell);

            for (int x = first.x; x <= last.x; x++)
            {
                for (int y = first.y; y <= last.y; y++)
                {
                    _roomCells.Add(new Vector2Int(x, y));
                }
            }
        }

        private Rect QueryRoomBounds()
        {
            bool hasCell = false;
            Rect bounds = Rect.zero;

            foreach (Vector2Int cell in _roomCells)
            {
                Rect cellRect = RectOf(cell);
                if (!hasCell)
                {
                    bounds = cellRect;
                    hasCell = true;
                    continue;
                }

                bounds = Rect.MinMaxRect(
                    Mathf.Min(bounds.xMin, cellRect.xMin),
                    Mathf.Min(bounds.yMin, cellRect.yMin),
                    Mathf.Max(bounds.xMax, cellRect.xMax),
                    Mathf.Max(bounds.yMax, cellRect.yMax));
            }

            return bounds;
        }

        private static float AngleOf(Vector2Int direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        private Vector2 ClosestPointOnEdge(Vector2Int cell, Vector2Int direction, Vector2 point)
        {
            float halfCell = CellSize * 0.5f;
            Vector2 along = new(Mathf.Abs(direction.y), Mathf.Abs(direction.x));
            Vector2 edgeCenter = CenterOf(cell) + (Vector2)direction * halfCell;
            float offset = Mathf.Clamp(Vector2.Dot(point - edgeCenter, along), -halfCell, halfCell);
            return edgeCenter + along * offset;
        }

        private static Vector2 QueryGridOrigin(IReadOnlyList<Vector2> floorCenters, float cellSize)
        {
            if (floorCenters.Count == 0)
            {
                return Vector2.zero;
            }

            Vector2 firstCenter = floorCenters[0];
            return new Vector2(Mathf.Repeat(firstCenter.x, cellSize), Mathf.Repeat(firstCenter.y, cellSize));
        }
    }
}