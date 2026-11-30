using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class RestartButtonView : MonoBehaviour
    {
        [SerializeField] private Button _button;

        private IPublisher<RestartLevelMessage> _restartLevelPublisher;

        [Inject]
        public void Construct(IPublisher<RestartLevelMessage> restartLevelPublisher)
        {
            _restartLevelPublisher = restartLevelPublisher;
        }

        private void Awake()
        {
            _button.onClick.AddListener(Restart);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(Restart);
        }

        private void Restart()
        {
            _button.interactable = false;
            _restartLevelPublisher.Publish(new RestartLevelMessage());
        }
    }
}
