using System.Collections.Generic;
using _Project.Code.App.Game.Guardian;
using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class PrepPhase
    {
        private const float FitTolerance = 0.01f;

        private readonly LevelGrid _grid;
        private readonly GameplayConfig _config;
        private readonly GuardConfig _guardConfig;

        private readonly Dictionary<ToolKind, int> _stock = new();
        private readonly Dictionary<ToolKind, int> _pickedUpStock = new();
        
        private readonly List<Watcher> _watchers = new();
        private readonly List<Vector2Int> _routeCells = new();
        private readonly List<Vector2> _confirmedRoute = new();

        public bool IsFinished { get; private set; }
        public IReadOnlyList<Watcher> Watchers => _watchers;
        public Watcher RoutingGuard { get; private set; }
        public IReadOnlyDictionary<ToolKind, int> PickedUpStock => _pickedUpStock;

        public PrepPhase(LevelGrid grid, GameplayConfig config, GuardConfig guardConfig, LevelProgress levelProgress)
        {
            _grid = grid;
            _config = config;
            _guardConfig = guardConfig;

            foreach (ToolStock item in levelProgress.Current.Stock)
            {
                _stock[item.Kind] = GetStock(item.Kind) + Mathf.Max(0, item.Count);
            }

            foreach (KeyValuePair<ToolKind, int> carried in levelProgress.CarriedStock)
            {
                _stock[carried.Key] = GetStock(carried.Key) + carried.Value;
            }
        }

        public int GetStock(ToolKind kind)
        {
            return _stock.TryGetValue(kind, out int count) ? count : 0;
        }

        public void PickUp(ToolKind kind)
        {
            _stock[kind] = GetStock(kind) + 1;
            _pickedUpStock[kind] = _pickedUpStock.TryGetValue(kind, out int count) ? count + 1 : 1;
        }

        public bool CanDrag(ToolKind kind)
        {
            return RoutingGuard == null && GetStock(kind) > 0;
        }

        public ToolPlacement QueryPlacement(ToolKind kind, Vector2 point, Vector2 size, Rect bounds)
        {
            return kind == ToolKind.Camera ? QueryCamera(point, size, bounds) : QueryGuard(point, size, bounds);
        }

        public bool TryPlace(ToolPlacement placement, out Watcher watcher)
        {
            watcher = null;
            
            if (!placement.IsValid || !CanDrag(placement.Kind) || OverlapsPlaced(placement.Kind, placement.Footprint))
            {
                return false;
            }

            _stock[placement.Kind] = GetStock(placement.Kind) - 1;
            
            watcher = new Watcher(placement.Kind, CreateCone(placement.Kind, placement.Position, placement.Angle),
                placement.Footprint);
            _watchers.Add(watcher);
            
            if (placement.Kind == ToolKind.Guard)
            {
                RoutingGuard = watcher;
            }

            return true;
        }

        public bool TryRerouteGuard(Vector2 point)
        {
            if (RoutingGuard != null)
            {
                return false;
            }

            float clickRadius = _config.InteractRadius * _grid.CellSize;
            foreach (Watcher watcher in _watchers)
            {
                if (watcher.Kind == ToolKind.Guard &&
                    (watcher.Position - point).sqrMagnitude <= clickRadius * clickRadius)
                {
                    RoutingGuard = watcher;
                    return true;
                }
            }

            return false;
        }

        public ToolPlacement QueryRoute(Vector2 point, Vector2 size, Rect bounds, List<Vector2> route)
        {
            if (!TryBuildRoute(point, route))
            {
                float facing = RoutingGuard != null ? RoutingGuard.Facing : _guardConfig.DefaultFacing;
                return CreateFree(ToolKind.Guard, point, size, facing, bounds);
            }

            Vector2 end = route[route.Count - 1];
            float endFacing = QueryStepFacing(route, route.Count - 1, RoutingGuard.Facing);
            
            return new ToolPlacement(ToolKind.Guard, end, endFacing,
                CreateFootprint(end, size), IsLongEnough(route));
        }

        public bool TryConfirmRoute(Vector2 point)
        {
            if (!TryBuildRoute(point, _confirmedRoute) || !IsLongEnough(_confirmedRoute))
            {
                return false;
            }

            Watcher guard = RoutingGuard;
           
            guard.SetPatrolRoute(_confirmedRoute);
            guard.MoveTo(guard.Position, QueryStepFacing(_confirmedRoute, 1, guard.Facing));
            
            RoutingGuard = null;
            return true;
        }

        public void CancelRoute()
        {
            if (RoutingGuard == null)
            {
                return;
            }

            if (!HasRoute(RoutingGuard))
            {
                _watchers.Remove(RoutingGuard);
                _stock[ToolKind.Guard] = GetStock(ToolKind.Guard) + 1;
            }

            RoutingGuard = null;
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
            CancelRoute();
            IsFinished = true;
        }

        private bool TryBuildRoute(Vector2 point, List<Vector2> route)
        {
            route.Clear();
            if (RoutingGuard == null)
            {
                return false;
            }

            Vector2 start = RoutingGuard.Position;
            if (!_grid.TryFindFloorPath(_grid.CellAt(start), _grid.CellAt(point), _routeCells))
            {
                return false;
            }

            route.Add(start);
            for (int index = 1; index < _routeCells.Count; index++)
            {
                route.Add(_grid.CenterOf(_routeCells[index]));
            }

            return true;
        }

        private bool IsLongEnough(IReadOnlyList<Vector2> route)
        {
            return route.Count - 1 >= _guardConfig.MinRouteLength;
        }

        private ToolPlacement QueryCamera(Vector2 point, Vector2 size, Rect bounds)
        {
            float cellSize = _grid.CellSize;
            if (!_grid.TryFindWallEdge(point, _config.CameraSnapDistance * cellSize, out Vector2 wallPoint,
                    out Vector2 inward))
            {
                return CreateFree(ToolKind.Camera, point, size, 0f, bounds);
            }

            Vector2 position = wallPoint + inward * (_config.CameraWallInset * cellSize);
            float angle = Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg;
            Rect footprint = CreateFootprint(position, size);
            bool isValid = Contains(bounds, footprint) && !footprint.Overlaps(_grid.RoomRect) &&
                           !OverlapsPlaced(ToolKind.Camera, footprint);
            return new ToolPlacement(ToolKind.Camera, position, angle, footprint, isValid);
        }

        private ToolPlacement QueryGuard(Vector2 point, Vector2 size, Rect bounds)
        {
            float facing = _guardConfig.DefaultFacing;
            Vector2Int cell = _grid.CellAt(point);
            if (!_grid.IsFloor(cell))
            {
                return CreateFree(ToolKind.Guard, point, size, facing, bounds);
            }

            Rect cellRect = _grid.RectOf(cell);
            Vector2 position = ClampCenter(point, size, cellRect);
            float corridorFacing = _grid.QueryCorridorFacing(cell, facing);
            Rect footprint = CreateFootprint(position, size);
            bool isValid = Contains(cellRect, footprint) && Contains(bounds, footprint) &&
                           !OverlapsPlaced(ToolKind.Guard, footprint);
            return new ToolPlacement(ToolKind.Guard, position, corridorFacing, footprint, isValid);
        }

        private ToolPlacement CreateFree(ToolKind kind, Vector2 point, Vector2 size, float facing, Rect bounds)
        {
            Vector2 position = ClampCenter(point, size, bounds);
            return new ToolPlacement(kind, position, facing, CreateFootprint(position, size), false);
        }

        private bool OverlapsPlaced(ToolKind kind, Rect footprint)
        {
            foreach (Watcher watcher in _watchers)
            {
                if (watcher.Kind == kind && watcher.Footprint.Overlaps(footprint))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasRoute(Watcher guard)
        {
            return guard.PatrolRoute.Count > 1;
        }

        private static Rect CreateFootprint(Vector2 position, Vector2 size)
        {
            return new Rect(position - size * 0.5f, size);
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            return inner.xMin >= outer.xMin - FitTolerance &&
                   inner.yMin >= outer.yMin - FitTolerance &&
                   inner.xMax <= outer.xMax + FitTolerance &&
                   inner.yMax <= outer.yMax + FitTolerance;
        }

        private static float QueryStepFacing(IReadOnlyList<Vector2> route, int stepIndex, float fallbackFacing)
        {
            if (stepIndex < 1 || stepIndex >= route.Count)
            {
                return fallbackFacing;
            }

            Vector2 step = route[stepIndex] - route[stepIndex - 1];
            return Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg;
        }

        private static Vector2 ClampCenter(Vector2 point, Vector2 size, Rect area)
        {
            return new Vector2(ClampAxis(point.x, size.x, area.xMin, area.xMax),
                ClampAxis(point.y, size.y, area.yMin, area.yMax));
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