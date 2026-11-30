using System;
using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [Serializable]
    public struct ToolStock
    {
        [field: SerializeField] public ToolKind Kind { get; private set; }
        [field: SerializeField, Min(0)] public int Count { get; private set; }
    }
}
