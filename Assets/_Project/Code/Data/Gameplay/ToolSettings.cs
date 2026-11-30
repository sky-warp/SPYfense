using System;
using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [Serializable]
    public sealed class ToolSettings
    {
        [field: SerializeField] public ToolKind Kind { get; private set; }
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public RectTransform Prefab { get; private set; }
        [field: SerializeField] public float FacingOffset { get; private set; }
    }
}
