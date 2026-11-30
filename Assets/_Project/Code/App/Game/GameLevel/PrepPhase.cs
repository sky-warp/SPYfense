using System.Collections.Generic;
using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class PrepPhase
    {
        private const float FitTolerance = 0.01f;

        private readonly LevelGrid _grid;
        private readonly GameplayConfig _config;
        private readonly Dictionary<ToolKind, int> _stock = new();
        private readonly List<Watcher> _watchers = new();

        public PrepPhase(LevelGrid grid, GameplayConfig config, IReadOnlyList<ToolStock> stock)
        {
            _grid = grid;
            _config = config;

            foreach (ToolStock item in stock)
            {
                _stock[item.Kind] = GetStock(item.Kind) + Mathf.Max(0, item.Count);
            }
        }

        public bool IsFinished { get; private set; }
        public IReadOnlyList<Watcher> Watchers => _watchers;

        public int GetStock(ToolKind kind)
        {
            return _stock.TryGetValue(kind, out int count) ? count : 0;
        }

        public bool CanDrag(ToolKind kind)
        {
            return !IsFinished && GetStock(kind) > 0;
        }

        public ToolPlacement QueryPlacement(ToolKind kind, Vector2 point, Vector2 size, float facing, Rect bounds)
        {
            return kind == ToolKind.Camera ? QueryCamera(point, size, bounds) : QueryGuard(point, size, facing, bounds);
        }

        public bool TryPlace(ToolPlacement placement, out Watcher watcher)
        {
            watcher = null;
            if (!placement.IsValid || !CanDrag(placement.Kind) || OverlapsPlaced(placement.Footprint))
            {
                return false;
            }

            _stock[placement.Kind] = GetStock(placement.Kind) - 1;
            watcher = new Watcher(placement.Kind, CreateCone(placement.Kind, placement.Position, placement.Angle), placement.Footprint);
            _watchers.Add(watcher);
            return true;
        }

        public float QueryTurnedFacing(Vector2 point, float facing, int turns)
        {
            return _grid.QueryCorridorFacing(_grid.CellAt(point), facing, turns);
        }

        public bool TryTurn(Watcher watcher)
        {
            if (IsFinished || watcher.Kind != ToolKind.Guard)
            {
                return false;
            }

            watcher.MoveTo(watcher.Position, QueryTurnedFacing(watcher.Position, watcher.Facing, 1));
            return true;
        }

        public VisionCone CreateCone(ToolKind kind, Vector2 position, float facing)
        {
            if (!_config.TryGetTool(kind, out ToolSettings settings))
            {
                return new VisionCone(position, facing, 0f, 0f);
            }

            return new VisionCone(position, facing, settings.FieldOfView, settings.ViewRange * _grid.CellSize);
        }

        public void Finish()
        {
            IsFinished = true;
        }

        private ToolPlacement QueryCamera(Vector2 point, Vector2 size, Rect bounds)
        {
            float cellSize = _grid.CellSize;
            if (!_grid.TryFindWallEdge(point, _config.CameraSnapDistance * cellSize, out Vector2 wallPoint, out Vector2 inward))
            {
                return CreateFree(ToolKind.Camera, point, size, 0f, bounds);
            }

            Vector2 position = wallPoint + inward * (_config.CameraWallInset * cellSize);
            float angle = Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg;
            Rect footprint = CreateFootprint(ToolKind.Camera, position, size, angle);
            bool isValid = Contains(bounds, footprint) && !footprint.Overlaps(_grid.RoomRect) && !OverlapsPlaced(footprint);
            return new ToolPlacement(ToolKind.Camera, position, angle, footprint, isValid);
        }

        private ToolPlacement QueryGuard(Vector2 point, Vector2 size, float facing, Rect bounds)
        {
            Vector2Int cell = _grid.CellAt(point);
            if (!_grid.IsFloor(cell))
            {
                return CreateFree(ToolKind.Guard, point, size, facing, bounds);
            }

            Rect cellRect = _grid.RectOf(cell);
            Vector2 position = ClampCenter(point, size, cellRect);
            float corridorFacing = _grid.QueryCorridorFacing(cell, facing, 0);
            Rect footprint = CreateFootprint(ToolKind.Guard, position, size, corridorFacing);
            bool isValid = Contains(cellRect, footprint) && Contains(bounds, footprint) && !OverlapsPlaced(footprint);
            return new ToolPlacement(ToolKind.Guard, position, corridorFacing, footprint, isValid);
        }

        private ToolPlacement CreateFree(ToolKind kind, Vector2 point, Vector2 size, float facing, Rect bounds)
        {
            Vector2 position = ClampCenter(point, size, bounds);
            return new ToolPlacement(kind, position, facing, CreateFootprint(kind, position, size, facing), false);
        }

        private Rect CreateFootprint(ToolKind kind, Vector2 position, Vector2 size, float angle)
        {
            float facingOffset = _config.TryGetTool(kind, out ToolSettings settings) ? settings.FacingOffset : 0f;
            bool isSideways = Mathf.Abs(Mathf.Sin((angle + facingOffset) * Mathf.Deg2Rad)) > 0.5f;
            Vector2 extent = isSideways ? new Vector2(size.y, size.x) : size;
            return new Rect(position - extent * 0.5f, extent);
        }

        private bool OverlapsPlaced(Rect footprint)
        {
            foreach (Watcher watcher in _watchers)
            {
                if (watcher.Footprint.Overlaps(footprint))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            return inner.xMin >= outer.xMin - FitTolerance &&
                   inner.yMin >= outer.yMin - FitTolerance &&
                   inner.xMax <= outer.xMax + FitTolerance &&
                   inner.yMax <= outer.yMax + FitTolerance;
        }

        private static Vector2 ClampCenter(Vector2 point, Vector2 size, Rect area)
        {
            return new Vector2(ClampAxis(point.x, size.x, area.xMin, area.xMax), ClampAxis(point.y, size.y, area.yMin, area.yMax));
        }

        private static float ClampAxis(float value, float size, float min, float max)
        {
            if (max - min <= size)
            {
                return (min + max) * 0.5f;
            }

            float halfSize = size * 0.5f;
            return Mathf.Clamp(value, min + halfSize, max - halfSize);
        }
    }
}
