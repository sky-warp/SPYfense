using System;
using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [Serializable]
    public sealed class ToolSettings
    {
        [field: SerializeField] public ToolKind Kind { get; private set; }
        [field: SerializeField] public RectTransform Prefab { get; private set; }
        [field: SerializeField] public FacingSprites Sprites { get; private set; } = new();
        [field: SerializeField] public Sprite DropSprite { get; private set; }
        [field: SerializeField, Range(1f, 360f)] public float FieldOfView { get; private set; } = 90f;
        [field: SerializeField, Min(0f)] public float ViewRange { get; private set; } = 2f;
        [field: SerializeField] public Color GizmoColor { get; private set; } = Color.yellow;
    }
}