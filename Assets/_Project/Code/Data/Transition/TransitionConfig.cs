using DG.Tweening;
using UnityEngine;

namespace _Project.Code.Data.Transition
{
    [CreateAssetMenu(fileName = "TransitionConfig", menuName = "Data/Transition/TransitionConfig")]
    public class TransitionConfig : ScriptableObject
    {
        [field: SerializeField] public float FadeInDuration { get; private set; } = 0.5f;
        [field: SerializeField] public Ease FadeInEase { get; private set; } = Ease.InQuad;
        [field: SerializeField] public float FadeOutDelay { get; private set; } = 0.2f;
        [field: SerializeField] public float FadeOutDuration { get; private set; } = 1f;
        [field: SerializeField] public Ease FadeOutEase { get; private set; } = Ease.OutQuad;
    }
}
