using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.Data.Transition;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LevelMenuView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private GameObject _pausedLabel;
        [SerializeField] private GameObject _lostLabel;
        [SerializeField] private GameObject _wonLabel;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _mainMenuButton;
        [SerializeField] private Button _settingsButton;

        private IPublisher<RestartLevelMessage> _restartLevelPublisher;
        private IPublisher<ExitToMainMenuMessage> _exitToMainMenuPublisher;
        
        private TransitionConfig _transitionConfig;

        [Inject]
        public void Construct(
            IPublisher<RestartLevelMessage> restartLevelPublisher,
            IPublisher<ExitToMainMenuMessage> exitToMainMenuPublisher,
            TransitionConfig transitionConfig)
        {
            _restartLevelPublisher = restartLevelPublisher;
            _exitToMainMenuPublisher = exitToMainMenuPublisher;
            _transitionConfig = transitionConfig;
        }

        private void Awake()
        {
            Hide();
            _restartButton.onClick.AddListener(Restart);
            _mainMenuButton.onClick.AddListener(ExitToMainMenu);
        }

        private void OnDestroy()
        {
            _restartButton.onClick.RemoveListener(Restart);
            _mainMenuButton.onClick.RemoveListener(ExitToMainMenu);
        }

        public void ShowPaused()
        {
            Show(_pausedLabel);
        }

        public void ShowLost()
        {
            Show(_lostLabel);
        }

        public Tween FadeInWon()
        {
            ShowLabel(_wonLabel);

            _settingsButton.gameObject.SetActive(false);

            SetWonButtonsActive(false);

            return _canvasGroup
                .DOFade(1f, _transitionConfig.FadeOutDuration)
                .SetEase(_transitionConfig.FadeOutEase);
        }

        public void ShowWonButtons()
        {
            SetWonButtonsActive(true);
            SetVisible(true);
        }

        public void Hide()
        {
            SetVisible(false);
        }

        private void Show(GameObject label)
        {
            ShowLabel(label);
            SetVisible(true);
        }

        private void ShowLabel(GameObject label)
        {
            _pausedLabel.SetActive(label == _pausedLabel);
            _lostLabel.SetActive(label == _lostLabel);
            _wonLabel.SetActive(label == _wonLabel);
        }

        private void SetWonButtonsActive(bool isActive)
        {
            _restartButton.gameObject.SetActive(isActive);
            _mainMenuButton.gameObject.SetActive(isActive);
        }

        private void SetVisible(bool isVisible)
        {
            _canvasGroup.alpha = isVisible ? 1f : 0f;
            _canvasGroup.interactable = isVisible;
            _canvasGroup.blocksRaycasts = isVisible;
        }

        private void Restart()
        {
            _canvasGroup.interactable = false;
            _restartLevelPublisher.Publish(new RestartLevelMessage());
        }

        private void ExitToMainMenu()
        {
            _canvasGroup.interactable = false;
            _exitToMainMenuPublisher.Publish(new ExitToMainMenuMessage());
        }
    }
}