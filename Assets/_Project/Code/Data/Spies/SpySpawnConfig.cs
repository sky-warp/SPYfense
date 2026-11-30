using UnityEngine;

namespace _Project.Code.Data.Spies
{
    [CreateAssetMenu(fileName = "SpySpawnConfig", menuName = "Data/Spies/Spy Spawn Config")]
    public sealed class SpySpawnConfig : ScriptableObject
    {
        [SerializeField] private SpyConfig _spyConfig;
        [SerializeField, Min(1)] private int _spyCount = 5;
        [SerializeField, Min(0f)] private float _spawnInterval = 0.75f;

        public SpyConfig SpyConfig => _spyConfig;
        public int SpyCount => _spyCount;
        public float SpawnInterval => _spawnInterval;
    }
}
