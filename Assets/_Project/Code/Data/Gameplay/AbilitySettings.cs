using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Code.Data.Gameplay
{
    [Serializable]
    public sealed class AbilitySettings
    {
        [field: SerializeField] public InputAction Input { get; private set; }
        [field: SerializeField, Min(0f)] public float Duration { get; private set; }
        [field: SerializeField, Min(0f)] public float Cooldown { get; private set; }
        [field: SerializeField] public FacingSprites Pose { get; private set; }
        [field: SerializeField, Min(0f)] public float PoseDuration { get; private set; }
    }
}