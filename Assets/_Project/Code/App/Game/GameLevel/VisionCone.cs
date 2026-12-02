using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public readonly struct VisionCone
    {
        private const float FullCircle = 360f;

        public VisionCone(Vector2 origin, float facing, float fieldOfView, float range)
            : this(origin, facing, fieldOfView, range, false)
        {
        }

        public VisionCone(Vector2 origin, float facing, float fieldOfView, float range, bool seesThroughWalls)
        {
            Origin = origin;
            Facing = facing;
            FieldOfView = fieldOfView;
            Range = range;
            SeesThroughWalls = seesThroughWalls;
        }

        public Vector2 Origin { get; }
        public float Facing { get; }
        public float FieldOfView { get; }
        public float Range { get; }
        public bool SeesThroughWalls { get; }

        public VisionCone MoveTo(Vector2 origin, float facing)
        {
            return new VisionCone(origin, facing, FieldOfView, Range, SeesThroughWalls);
        }

        public bool Contains(Vector2 point)
        {
            Vector2 offset = point - Origin;
            float sqrDistance = offset.sqrMagnitude;
            if (sqrDistance > Range * Range)
            {
                return false;
            }

            if (sqrDistance <= Mathf.Epsilon || FieldOfView >= FullCircle)
            {
                return true;
            }

            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.DeltaAngle(Facing, angle)) <= FieldOfView * 0.5f;
        }

        public bool CanSee(Vector2 point, LevelGrid grid)
        {
            return Contains(point) && (SeesThroughWalls || grid.HasLineOfSight(Origin, point));
        }
    }
}