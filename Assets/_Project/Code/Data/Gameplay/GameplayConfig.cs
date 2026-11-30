using System;
using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [CreateAssetMenu(fileName = "GameplayConfig", menuName = "Data/Gameplay/GameplayConfig")]
    public sealed class GameplayConfig : ScriptableObject
    {
        [field: Header("Grid")]
        [field: SerializeField, Min(1f)] public float CellSize { get; private set; } = 100f;

        [field: Header("Tools")]
        [field: SerializeField] public ToolSettings[] Tools { get; private set; } = Array.Empty<ToolSettings>();
        [field: SerializeField] public Color ValidColor { get; private set; } = Color.green;
        [field: SerializeField] public Color InvalidColor { get; private set; } = Color.red;
        [field: SerializeField, Range(0f, 1f)] public float TintStrength { get; private set; } = 0.35f;
        [field: SerializeField, Range(0f, 1f)] public float PreviewAlpha { get; private set; } = 0.75f;
        [field: SerializeField, Range(0f, 1f)] public float EmptySlotAlpha { get; private set; } = 0.4f;
        [field: SerializeField] public string SlotLabelFormat { get; private set; } = "{0}\n\nx{1}";
        [field: SerializeField, Min(0f)] public float PlacePunchScale { get; private set; } = 0.15f;
        [field: SerializeField, Min(0f)] public float PlacePunchDuration { get; private set; } = 0.2f;

        [field: Header("Camera")]
        [field: SerializeField, Range(1f, 360f)] public float CameraFieldOfView { get; private set; } = 100f;
        [field: SerializeField, Min(0f)] public float CameraRange { get; private set; } = 2f;
        [field: SerializeField, Min(0f)] public float CameraSnapDistance { get; private set; } = 0.3f;
        [field: SerializeField] public float CameraWallInset { get; private set; }
        [field: SerializeField] public Color CameraGizmoColor { get; private set; } = new(1f, 0.85f, 0.2f, 1f);
        [field: SerializeField, Min(1)] public int CameraGizmoSegments { get; private set; } = 16;

        [field: Header("Avatar")]
        [field: SerializeField, Min(0f)] public float AvatarSpeed { get; private set; } = 3f;
        [field: SerializeField, Min(0f)] public float AvatarTurnSpeed { get; private set; } = 720f;
        [field: SerializeField, Range(0.05f, 0.49f)] public float AvatarHalfSize { get; private set; } = 0.4f;
        [field: SerializeField] public float AvatarFacingOffset { get; private set; } = -90f;
        [field: SerializeField, Min(0f)] public float AvatarStopDistance { get; private set; } = 0.05f;

        public bool TryGetTool(ToolKind kind, out ToolSettings settings)
        {
            foreach (ToolSettings tool in Tools)
            {
                if (tool.Kind == kind)
                {
                    settings = tool;
                    return true;
                }
            }

            settings = null;
            return false;
        }
    }
}
