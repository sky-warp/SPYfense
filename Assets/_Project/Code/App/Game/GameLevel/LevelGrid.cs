using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelGrid
    {
        private const float MaxStepInCells = 0.45f;
        private const float SightStepInCells = 0.25f;

        private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private readonly HashSet<Vector2Int> _floorCells = new();
        private readonly HashSet<Vector2Int> _roomCells = new();
        private readonly Queue<Vector2Int> _frontier = new();
        private readonly Dictionary<Vector2Int, Vector2Int> _cameFrom = new();

        public LevelGrid(float cellSize, IReadOnlyList<Vector2> floorCenters, Rect roomRect)
        {
            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), cellSize, "Cell size must be positive.");
            }

            CellSize = cellSize;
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

        public float CellSize { get; }
        public Rect RoomRect { get; }

        public Vector2Int CellAt(Vector2 point)
        {
            return new Vector2Int(Mathf.FloorToInt(point.x / CellSize + 0.5f), Mathf.FloorToInt(point.y / CellSize + 0.5f));
        }

        public Vector2 CenterOf(Vector2Int cell)
        {
            return new Vector2(cell.x * CellSize, cell.y * CellSize);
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
            Vector2 offset = to - from;
            float distance = offset.magnitude;
            Vector2 direction = distance > Mathf.Epsilon ? offset / distance : Vector2.zero;
            float step = CellSize * SightStepInCells;

            for (float travelled = step; travelled < distance; travelled += step)
            {
                if (!IsWalkable(CellAt(from + direction * travelled)))
                {
                    return false;
                }
            }

            return IsWalkable(CellAt(to));
        }

        public bool TryFindPath(Vector2Int start, Vector2Int goal, List<Vector2Int> path)
        {
            path.Clear();
            if (!IsWalkable(start) || !IsWalkable(goal))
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
                    if (IsWalkable(next) && !_cameFrom.ContainsKey(next))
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

        public float QueryCorridorFacing(Vector2Int cell, float facing, int turns)
        {
            int current = -1;
            float smallestDelta = float.PositiveInfinity;
            for (int index = 0; index < Directions.Length; index++)
            {
                float delta = Mathf.Abs(Mathf.DeltaAngle(facing, AngleOf(Directions[index])));
                if (IsFloor(cell + Directions[index]) && delta < smallestDelta)
                {
                    smallestDelta = delta;
                    current = index;
                }
            }

            if (current < 0)
            {
                return facing;
            }

            int step = turns > 0 ? 1 : -1;
            for (int turn = 0; turn < Mathf.Abs(turns); turn++)
            {
                do
                {
                    current = (current + step + Directions.Length) % Directions.Length;
                }
                while (!IsFloor(cell + Directions[current]));
            }

            return AngleOf(Directions[current]);
        }

        public Vector2Int QueryFloorRunEnd(Vector2Int cell, Vector2Int direction)
        {
            Vector2Int last = cell;
            while (IsFloor(last + direction))
            {
                last += direction;
            }

            return last;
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
            return IsWalkable(CellAt(new Vector2(center.x - halfExtents.x, center.y - halfExtents.y))) &&
                   IsWalkable(CellAt(new Vector2(center.x + halfExtents.x, center.y - halfExtents.y))) &&
                   IsWalkable(CellAt(new Vector2(center.x - halfExtents.x, center.y + halfExtents.y))) &&
                   IsWalkable(CellAt(new Vector2(center.x + halfExtents.x, center.y + halfExtents.y)));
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
    }
}
