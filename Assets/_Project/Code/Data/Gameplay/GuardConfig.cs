using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [CreateAssetMenu(fileName = "GuardConfig", menuName = "Data/Gameplay/GuardConfig")]
    public sealed class GuardConfig : ScriptableObject
    {
        [field: SerializeField] public float DefaultFacing { get; private set; }
        [field: SerializeField, Min(0f)] public float Speed { get; private set; }
        [field: SerializeField, Min(0f)] public float TurnSpeed { get; private set; }
        [field: SerializeField, Min(0f)] public float TouchDistance { get; private set; }
        [field: SerializeField, Min(0f)] public float ShotInterval { get; private set; }
        [field: SerializeField, Min(1)] public int MinRouteLength { get; private set; }
        [field: SerializeField] public Color KnockedOutColor { get; private set; }

        [field: Header("Patrol dots")]
        [field: SerializeField]
        public Sprite PatrolDotSprite { get; private set; }

        [field: SerializeField] public Color PatrolDotColor { get; private set; }

        [field: SerializeField, Range(0.01f, 1f)]
        public float PatrolDotSize { get; private set; }
    }
}