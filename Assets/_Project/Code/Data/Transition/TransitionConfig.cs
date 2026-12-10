using DG.Tweening;
using UnityEngine;

namespace _Project.Code.Data.Transition
{
    [CreateAssetMenu(fileName = "TransitionConfig", menuName = "Data/Transition/TransitionConfig")]
    public class TransitionConfig : ScriptableObject
    {
        [field: SerializeField] public float FadeInDuration { get; private set; }
        [field: SerializeField] public Ease FadeInEase { get; private set; }
        [field: SerializeField] public float FadeOutDelay { get; private set; }
        [field: SerializeField] public float FadeOutDuration { get; private set; }
        [field: SerializeField] public Ease FadeOutEase { get; private set; }
    }
}