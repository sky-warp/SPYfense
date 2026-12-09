using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Code.Data.Gameplay
{
    [Serializable]
    public sealed class AbilitySettings
    {
        public AbilitySettings(string name, string binding)
        {
            Input = new InputAction(name, InputActionType.Button, binding);
        }

        [field: SerializeField] public InputAction Input { get; private set; }
        [field: SerializeField, Min(0f)] public float Duration { get; private set; } = 2f;
        [field: SerializeField, Min(0f)] public float Cooldown { get; private set; } = 15f;
        [field: SerializeField] public FacingSprites Pose { get; private set; } = new();
        [field: SerializeField, Min(0f)] public float PoseDuration { get; private set; } = 0.5f;
    }
}