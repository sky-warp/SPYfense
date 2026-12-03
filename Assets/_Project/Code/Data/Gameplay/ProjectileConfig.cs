using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [CreateAssetMenu(fileName = "ProjectileConfig", menuName = "Data/Gameplay/ProjectileConfig")]
    public sealed class ProjectileConfig : ScriptableObject
    {
        [field: SerializeField] public RectTransform Prefab { get; private set; }
        [field: SerializeField, Min(0.1f)] public float Speed { get; private set; } = 8f;
        [field: SerializeField, Min(0.01f)] public float HitRadius { get; private set; } = 0.4f;
    }
}