using DG.Tweening;
using UnityEngine;

namespace _Project.Code.Data.Transition
{
    [CreateAssetMenu(fileName = "FinaleConfig", menuName = "Data/Transition/FinaleConfig")]
    public sealed class FinaleConfig : ScriptableObject
    {
        [field: SerializeField, Min(0f)] public float GrowDuration { get; private set; }
        [field: SerializeField] public Ease GrowEase { get; private set; }
        [field: SerializeField, Min(0)] public int BlinkCount { get; private set; }
        [field: SerializeField, Min(0f)] public float BlinkInterval { get; private set; }
        [field: SerializeField, Min(0f)] public float BlinkDuration { get; private set; }
        [field: SerializeField, Min(0f)] public float FlashInDuration { get; private set; }
        [field: SerializeField, Min(0f)] public float FlashHoldDuration { get; private set; }
        [field: SerializeField, Min(0f)] public float FlashOutDuration { get; private set; }
        [field: SerializeField] public Sprite FinalCoreSprite { get; private set; }
        [field: SerializeField, Min(0f)] public float BlackoutDelay { get; private set; }
        [field: SerializeField, Min(0f)] public float ButtonsDelay { get; private set; }
    }
}