using System;
using _Project.Code.Data.Spies;
using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "Data/Gameplay/LevelConfig")]
    public sealed class LevelConfig : ScriptableObject
    {
        [field: SerializeField] public RectTransform Environment { get; private set; }
        [field: SerializeField] public ToolStock[] Stock { get; private set; } = Array.Empty<ToolStock>();
        [field: SerializeField] public SpyWave[] Waves { get; private set; } = Array.Empty<SpyWave>();
    }
}