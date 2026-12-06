using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Code.Data.Gameplay
{
    [CreateAssetMenu(fileName = "GameplayConfig", menuName = "Data/Gameplay/GameplayConfig")]
    public sealed class GameplayConfig : ScriptableObject
    {
        [field: Header("Levels")]
        [field: SerializeField]
        public LevelConfig[] Levels { get; private set; } = Array.Empty<LevelConfig>();

        [field: SerializeField, Min(0f)] public float NextLevelDelay { get; private set; } = 1.5f;

        [field: Header("Grid")]
        [field: SerializeField, Min(1f)]
        public float CellSize { get; private set; } = 100f;

        [field: Header("Tools")]
        [field: SerializeField]
        public ToolSettings[] Tools { get; private set; } = Array.Empty<ToolSettings>();

        [field: SerializeField] public Color ValidColor { get; private set; } = Color.green;
        [field: SerializeField] public Color InvalidColor { get; private set; } = Color.red;
        [field: SerializeField, Range(0f, 1f)] public float TintStrength { get; private set; } = 0.35f;
        [field: SerializeField, Range(0f, 1f)] public float PreviewAlpha { get; private set; } = 0.75f;
        [field: SerializeField, Range(0f, 1f)] public float EmptySlotAlpha { get; private set; } = 0.4f;
        [field: SerializeField, Min(0f)] public float PlacePunchScale { get; private set; } = 0.15f;
        [field: SerializeField, Min(0f)] public float PlacePunchDuration { get; private set; } = 0.2f;
        [field: SerializeField, Min(1)] public int GizmoSegments { get; private set; } = 16;

        [field: Header("Camera")]
        [field: SerializeField, Min(0f)]
        public float CameraSnapDistance { get; private set; } = 0.3f;

        [field: SerializeField] public float CameraWallInset { get; private set; }

        [field: Header("Guard")]
        [field: SerializeField]
        public float GuardDefaultFacing { get; private set; }

        [field: SerializeField, Min(0f)] public float GuardSpeed { get; private set; } = 2f;
        [field: SerializeField, Min(0f)] public float GuardTurnSpeed { get; private set; } = 360f;
        [field: SerializeField, Min(0f)] public float GuardTouchDistance { get; private set; } = 0.6f;
        [field: SerializeField, Min(0f)] public float GuardShotInterval { get; private set; } = 1f;
        [field: SerializeField, Min(1)] public int GuardMinRouteLength { get; private set; } = 5;
        [field: SerializeField] public Sprite PatrolDotSprite { get; private set; }
        [field: SerializeField] public Color PatrolDotColor { get; private set; } = new(0.2f, 1f, 0.2f, 0.85f);

        [field: SerializeField, Range(0.01f, 1f)]
        public float PatrolDotSize { get; private set; } = 0.15f;

        [field: Header("Surveillance")]
        [field: SerializeField, Min(1f)]
        public float SpottedSpeedMultiplier { get; private set; } = 1.5f;

        [field: SerializeField, Min(0f)] public float StartleDuration { get; private set; } = 0.5f;

        [field: SerializeField] public RectTransform LastKnownPositionPrefab { get; private set; }
        [field: SerializeField, Min(0f)] public float LastKnownPositionDuration { get; private set; } = 10f;
        [field: SerializeField, Min(0f)] public float LastKnownPositionFadeDuration { get; private set; } = 1f;

        [field: Header("Fog of war")]
        [field: SerializeField]
        public Color FogColor { get; private set; } = new(0.02f, 0.03f, 0.06f, 0.85f);

        [field: SerializeField, Range(0.1f, 5f)]
        public float FogRayAngle { get; private set; } = 0.5f;

        [field: Header("Avatar")]
        [field: SerializeField, Min(0f)]
        public float AvatarSpeed { get; private set; } = 3f;

        [field: SerializeField, Min(0f)] public float AvatarTurnSpeed { get; private set; } = 720f;

        [field: SerializeField, Range(0.05f, 0.49f)]
        public float AvatarHalfSize { get; private set; } = 0.4f;

        [field: SerializeField] public float AvatarFacingOffset { get; private set; } = -90f;
        [field: SerializeField, Min(0f)] public float AvatarStopDistance { get; private set; } = 0.05f;

        [field: SerializeField, Range(1f, 360f)]
        public float AvatarFieldOfView { get; private set; } = 120f;

        [field: SerializeField, Min(0f)] public float AvatarViewRange { get; private set; } = 2f;
        [field: SerializeField] public Color AvatarGizmoColor { get; private set; } = new(1f, 0.35f, 1f, 1f);
        [field: SerializeField] public bool AvatarMovesByKeyboard { get; private set; }
        [field: SerializeField] public InputAction AvatarMoveInput { get; private set; } = CreateMoveInput();

        [field: Header("Abilities")]
        [field: SerializeField]
        public AbilitySettings Stun { get; private set; } = new("Stun", "<Mouse>/rightButton");

        [field: SerializeField] public AbilitySettings Scan { get; private set; } = new("Scan", "<Keyboard>/space");

        [field: SerializeField, Range(1f, 360f)]
        public float ScanFieldOfView { get; private set; } = 360f;

        [field: SerializeField, Min(0f)] public float ScanRange { get; private set; } = 4f;
        [field: SerializeField] public bool ScanSeesThroughWalls { get; private set; } = true;
        [field: SerializeField] public Color AbilityCooldownColor { get; private set; } = new(0f, 0f, 0f, 0.6f);

        [field: SerializeField, Range(0f, 1f)]
        public float AbilityBlockedAlpha { get; private set; } = 0.35f;

        [field: Header("Target item")]
        [field: SerializeField]
        public InputAction InteractInput { get; private set; } =
            new("Interact", InputActionType.Button, "<Mouse>/leftButton");

        [field: SerializeField, Min(0f)] public float InteractRadius { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float ItemPickUpReach { get; private set; } = 1.5f;
        [field: SerializeField, Min(1f)] public float ItemHealth { get; private set; } = 50f;
        [field: SerializeField, Min(0f)] public float ItemHealthLossPerSecond { get; private set; } = 1f;
        [field: SerializeField, Min(0f)] public float EscapeWindow { get; private set; } = 2f;

        [field: Header("Drops")]
        [field: SerializeField, Range(0f, 1f)]
        public float DropChance { get; private set; } = 0.3f;

        [field: SerializeField, Range(0.05f, 1f)] public float DropScale { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float DropScatter { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float DropJumpPower { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float DropJumpDuration { get; private set; } = 0.4f;
        [field: SerializeField, Min(0f)] public float DropPickUpReach { get; private set; } = 2f;

        [field: Header("Menu")]
        [field: SerializeField]
        public InputAction MenuInput { get; private set; } =
            new("Menu", InputActionType.Button, "<Keyboard>/escape");

        [field: Header("Cheats")]
        [field: SerializeField]
        public bool CheatsEnabled { get; private set; } = true;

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

        private static InputAction CreateMoveInput()
        {
            InputAction input = new("Move", expectedControlType: "Vector2");

            input.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            return input;
        }
    }
}