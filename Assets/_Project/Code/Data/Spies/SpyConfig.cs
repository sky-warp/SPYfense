using UnityEngine;

namespace _Project.Code.Data.Spies
{
    [CreateAssetMenu(fileName = "SpyConfig", menuName = "Data/Spies/Spy Config")]
    public sealed class SpyConfig : ScriptableObject
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0.01f)] private float _moveSpeed = 200f;
        [SerializeField, Min(1)] private int _shotsToKill = 2;
        [SerializeField] private Color _woundedHealthBarColor = Color.red;

        public GameObject Prefab => _prefab;
        public float MoveSpeed => _moveSpeed;
        public int ShotsToKill => _shotsToKill;
        public Color WoundedHealthBarColor => _woundedHealthBarColor;
    }
}
