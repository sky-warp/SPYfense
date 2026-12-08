using System;
using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [Serializable]
    public sealed class ToolSettings
    {
        [field: SerializeField] public ToolKind Kind { get; private set; }
        [field: SerializeField] public RectTransform Prefab { get; private set; }
        [field: SerializeField] public Sprite FacingLeft { get; private set; }
        [field: SerializeField] public Sprite FacingRight { get; private set; }
        [field: SerializeField] public Sprite FacingDown { get; private set; }
        [field: SerializeField] public Sprite FacingUp { get; private set; }
        [field: SerializeField, Range(1f, 360f)] public float FieldOfView { get; private set; } = 90f;
        [field: SerializeField, Min(0f)] public float ViewRange { get; private set; } = 2f;
        [field: SerializeField] public Color GizmoColor { get; private set; } = Color.yellow;

        public Sprite QueryFacingSprite(float facing)
        {
            int quarterTurns = Mathf.RoundToInt(Mathf.Repeat(facing, 360f) / 90f) % 4;
            return quarterTurns switch
            {
                0 => FacingRight,
                1 => FacingUp,
                2 => FacingLeft,
                _ => FacingDown
            };
        }
    }
}