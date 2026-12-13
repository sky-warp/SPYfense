using UnityEngine;

namespace _Project.Code.Data.Spies
{
    [CreateAssetMenu(fileName = "SpyConfig", menuName = "Data/Spies/Spy Config")]
    public sealed class SpyConfig : ScriptableObject
    {
        [SerializeField] private SpyType _type;
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0.01f)] private float _moveSpeed;
        [SerializeField, Min(1)] private int _shotsToKill;
        [SerializeField] private Color _woundedHealthBarColor;
        [SerializeField, Min(0f)] private float _corpseDuration;
        [SerializeField] private SpySprites _facingLeft;
        [SerializeField] private SpySprites _facingRight;
        [SerializeField] private SpySprites _facingDown;
        [SerializeField] private SpySprites _facingUp;
        [SerializeField, Min(0.01f)] private float _runFrameRate;
        [SerializeField, Min(0)] private int _fleeSteps;
        [SerializeField, Min(0f)] private float _abilityDuration;
        [SerializeField, Min(0f)] private float _abilityCooldown;
        [SerializeField, Min(0f)] private float _abilityPoseDuration;

        public SpyType Type => _type;
        public GameObject Prefab => _prefab;
        public float MoveSpeed => _moveSpeed;
        public int ShotsToKill => _shotsToKill;
        public Color WoundedHealthBarColor => _woundedHealthBarColor;
        public float CorpseDuration => _corpseDuration;
        public SpySprites FacingLeft => _facingLeft;
        public SpySprites FacingRight => _facingRight;
        public SpySprites FacingDown => _facingDown;
        public SpySprites FacingUp => _facingUp;
        public float RunFrameRate => _runFrameRate;
        public int FleeSteps => _fleeSteps;
        public float AbilityDuration => _abilityDuration;
        public float AbilityCooldown => _abilityCooldown;
        public float AbilityPoseDuration => _abilityPoseDuration;
    }
}