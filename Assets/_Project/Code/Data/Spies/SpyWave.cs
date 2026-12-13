using System;
using UnityEngine;

namespace _Project.Code.Data.Spies
{
    [Serializable]
    public struct SpyWave
    {
        [field: SerializeField, Min(1)] public int Count { get; private set; }
        [field: SerializeField, Min(1)] public int SpiesPerSpawn { get; private set; }
        [field: SerializeField, Min(0f)] public float SpawnInterval { get; private set; }
        [field: SerializeField, Min(0f)] public float StartDelay { get; private set; }
    }
}