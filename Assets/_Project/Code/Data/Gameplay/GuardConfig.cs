using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [CreateAssetMenu(fileName = "GuardConfig", menuName = "Data/Gameplay/GuardConfig")]
    public sealed class GuardConfig : ScriptableObject
    {
        [field: SerializeField] public float DefaultFacing { get; private set; }
        [field: SerializeField, Min(0f)] public float Speed { get; private set; } = 2f;
        [field: SerializeField, Min(0f)] public float TurnSpeed { get; private set; } = 360f;
        [field: SerializeField, Min(0f)] public float TouchDistance { get; private set; } = 0.6f;
        [field: SerializeField, Min(0f)] public float ShotInterval { get; private set; } = 1f;
        [field: SerializeField, Min(1)] public int MinRouteLength { get; private set; } = 5;

        [field: Header("Patrol dots")]
        [field: SerializeField]
        public Sprite PatrolDotSprite { get; private set; }

        [field: SerializeField] public Color PatrolDotColor { get; private set; } = new(0.2f, 1f, 0.2f, 0.85f);

        [field: SerializeField, Range(0.01f, 1f)]
        public float PatrolDotSize { get; private set; } = 0.15f;
    }
}