using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Code.Data.Gameplay
{
    [CreateAssetMenu(fileName = "GameplayConfig", menuName = "Data/Gameplay/GameplayConfig")]
    public sealed class GameplayConfig : ScriptableObject
    {
        [field: Header("Levels")]
        [field: SerializeField]
        public LevelConfig[] Levels { get; private set; }

        [field: SerializeField, Min(0f)] public float NextLevelDelay { get; private set; }

        [field: Header("Grid")]
        [field: SerializeField, Min(1f)]
        public float CellSize { get; private set; }

        [field: Header("Tools")]
        [field: SerializeField]
        public ToolSettings[] Tools { get; private set; }

        [field: SerializeField] public Color ValidColor { get; private set; }
        [field: SerializeField] public Color InvalidColor { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float TintStrength { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float PreviewAlpha { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float EmptySlotAlpha { get; private set; }
        [field: SerializeField, Min(0f)] public float PlacePunchScale { get; private set; }
        [field: SerializeField, Min(0f)] public float PlacePunchDuration { get; private set; }
        [field: SerializeField, Min(1)] public int GizmoSegments { get; private set; }

        [field: Header("Camera")]
        [field: SerializeField, Min(0f)]
        public float CameraSnapDistance { get; private set; }

        [field: SerializeField] public float CameraWallInset { get; private set; }

        [field: Header("Surveillance")]
        [field: SerializeField, Min(1f)]
        public float SpottedSpeedMultiplier { get; private set; }

        [field: SerializeField, Min(0f)] public float StartleDuration { get; private set; }
        [field: SerializeField, Min(0f)] public float StartleCooldown { get; private set; }
        [field: SerializeField, Min(0f)] public float LostSightDelay { get; private set; }
        [field: SerializeField, Min(1)] public int MaxSpyRoutes { get; private set; }

        [field: SerializeField] public RectTransform LastKnownPositionPrefab { get; private set; }
        [field: SerializeField, Min(0f)] public float LastKnownPositionDuration { get; private set; }
        [field: SerializeField, Min(0f)] public float LastKnownPositionFadeDuration { get; private set; }

        [field: Header("Fog of war")]
        [field: SerializeField]
        public Color FogColor { get; private set; }

        [field: SerializeField, Range(0.1f, 5f)]
        public float FogRayAngle { get; private set; }

        [field: Header("Avatar")]
        [field: SerializeField, Min(0f)]
        public float AvatarSpeed { get; private set; }

        [field: SerializeField, Min(0f)] public float AvatarTurnSpeed { get; private set; }

        [field: SerializeField, Range(0.05f, 0.49f)]
        public float AvatarHalfSize { get; private set; }

        [field: SerializeField] public float AvatarStartFacing { get; private set; }
        [field: SerializeField] public FacingSprites AvatarSprites { get; private set; }
        [field: SerializeField, Min(0f)] public float AvatarWalkFrameRate { get; private set; }
        [field: SerializeField, Min(0f)] public float AvatarAimDeadZone { get; private set; }

        [field: SerializeField, Range(1f, 360f)]
        public float AvatarFieldOfView { get; private set; }

        [field: SerializeField, Min(0f)] public float AvatarViewRange { get; private set; }
        [field: SerializeField] public Color AvatarGizmoColor { get; private set; }
        [field: SerializeField] public InputAction AvatarMoveInput { get; private set; }

        [field: Header("Abilities")]
        [field: SerializeField]
        public AbilitySettings Stun { get; private set; }

        [field: SerializeField] public AbilitySettings Scan { get; private set; }

        [field: SerializeField, Range(1f, 360f)]
        public float ScanFieldOfView { get; private set; }

        [field: SerializeField, Min(0f)] public float ScanRange { get; private set; }
        [field: SerializeField] public bool ScanSeesThroughWalls { get; private set; }
        [field: SerializeField] public Color AbilityCooldownColor { get; private set; }

        [field: SerializeField, Range(0f, 1f)]
        public float AbilityBlockedAlpha { get; private set; }

        [field: Header("Target item")]
        [field: SerializeField]
        public InputAction InteractInput { get; private set; }

        [field: SerializeField, Min(0f)] public float InteractRadius { get; private set; }
        [field: SerializeField, Min(0f)] public float ItemPickUpReach { get; private set; }
        [field: SerializeField, Min(1f)] public float ItemHealth { get; private set; }
        [field: SerializeField, Min(0f)] public float ItemHealthLossPerSecond { get; private set; }
        [field: SerializeField, Min(0f)] public float EscapeWindow { get; private set; }
        [field: SerializeField] public Sprite ItemHomeSprite { get; private set; }
        [field: SerializeField] public Sprite ItemAwaySprite { get; private set; }
        [field: SerializeField] public Sprite ItemBlinkSprite { get; private set; }
        [field: SerializeField, Min(0.1f)] public float ItemBlinkInterval { get; private set; }
        [field: SerializeField, Min(0f)] public float ItemBlinkDuration { get; private set; }

        [field: Header("Drops")]
        [field: SerializeField, Range(0f, 1f)]
        public float DropChance { get; private set; }

        [field: SerializeField, Range(0.1f, 2f)] public float DropSize { get; private set; }
        [field: SerializeField, Min(0f)] public float DropScatter { get; private set; }
        [field: SerializeField, Min(0f)] public float DropJumpPower { get; private set; }
        [field: SerializeField, Min(0f)] public float DropJumpDuration { get; private set; }
        [field: SerializeField, Min(0f)] public float DropPickUpReach { get; private set; }

        [field: Header("Menu")]
        [field: SerializeField]
        public InputAction MenuInput { get; private set; }

        [field: Header("Cheats")]
        [field: SerializeField]
        public bool CheatsEnabled { get; private set; }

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