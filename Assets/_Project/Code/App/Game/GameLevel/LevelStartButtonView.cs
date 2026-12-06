using _Project.Code.App.Game.GameLevel.Messages;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class LevelStartButtonView : MonoBehaviour
    {
        [SerializeField] private Button _button;

        private IPublisher<StartLevelMessage> _startLevelPublisher;

        [Inject]
        public void Construct(IPublisher<StartLevelMessage> startLevelPublisher)
        {
            _startLevelPublisher = startLevelPublisher;
        }

        private void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();

            _button.onClick.AddListener(StartLevel);
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(StartLevel);
        }

        private void StartLevel()
        {
            _button.interactable = false;
            _startLevelPublisher.Publish(new StartLevelMessage());
            _button.gameObject.SetActive(false);
        }
    }
}