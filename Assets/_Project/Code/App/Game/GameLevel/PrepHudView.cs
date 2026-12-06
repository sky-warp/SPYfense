using System;
using _Project.Code.App.Game.GameLevel.Messages;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class PrepHudView : MonoBehaviour
    {
        [SerializeField] private GameObject[] _hiddenOnStart;
        [SerializeField] private GameObject[] _shownOnStart;

        private PrepPhase _prepPhase;
        private ISubscriber<StartLevelMessage> _startLevelSubscriber;
        private IDisposable _startLevelSubscription;

        [Inject]
        public void Construct(PrepPhase prepPhase, ISubscriber<StartLevelMessage> startLevelSubscriber)
        {
            _prepPhase = prepPhase;
            _startLevelSubscriber = startLevelSubscriber;
        }

        private void Start()
        {
            SetActive(_shownOnStart, false);
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => FinishPrep());
        }

        private void OnDestroy()
        {
            _startLevelSubscription?.Dispose();
        }

        private void FinishPrep()
        {
            _prepPhase.Finish();
            SetActive(_hiddenOnStart, false);
            SetActive(_shownOnStart, true);
        }

        private static void SetActive(GameObject[] targets, bool isActive)
        {
            foreach (GameObject target in targets)
            {
                target.SetActive(isActive);
            }
        }
    }
}