using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public readonly struct ToolPlacement
    {
        public ToolPlacement(ToolKind kind, Vector2 position, float angle, Rect footprint, bool isValid)
        {
            Kind = kind;
            Position = position;
            Angle = angle;
            Footprint = footprint;
            IsValid = isValid;
        }

        public ToolKind Kind { get; }
        public Vector2 Position { get; }
        public float Angle { get; }
        public Rect Footprint { get; }
        public bool IsValid { get; }
    }
}
