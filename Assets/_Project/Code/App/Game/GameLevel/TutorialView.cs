using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    [DisallowMultipleComponent]
    public sealed class TutorialView : MonoBehaviour
    {
        [SerializeField] private Button _okButton;

        private LevelProgress _levelProgress;

        [Inject]
        public void Construct(LevelProgress levelProgress)
        {
            _levelProgress = levelProgress;
            gameObject.SetActive(levelProgress.IsTutorialPending);
        }

        private void Awake()
        {
            _okButton.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            _okButton.onClick.RemoveListener(Close);
        }

        private void Close()
        {
            _levelProgress.MarkTutorialSeen();
            gameObject.SetActive(false);
        }
    }
}