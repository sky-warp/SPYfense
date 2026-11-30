using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class Watcher
    {
        public Watcher(ToolKind kind, VisionCone cone, Rect footprint)
        {
            Kind = kind;
            Cone = cone;
            Footprint = footprint;
        }

        public ToolKind Kind { get; }
        public Rect Footprint { get; }
        public VisionCone Cone { get; private set; }
        public Vector2 Position => Cone.Origin;
        public float Facing => Cone.Facing;

        public bool CanSee(Vector2 point, LevelGrid grid)
        {
            return Cone.Contains(point) && grid.HasLineOfSight(Position, point);
        }

        public void MoveTo(Vector2 position, float facing)
        {
            Cone = Cone.MoveTo(position, facing);
        }
    }
}
