using System;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class PrepHudView : MonoBehaviour
    {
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
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => FinishPrep());
        }

        private void OnDestroy()
        {
            _startLevelSubscription?.Dispose();
        }

        private void FinishPrep()
        {
            _prepPhase.Finish();
            gameObject.SetActive(false);
        }
    }
}
