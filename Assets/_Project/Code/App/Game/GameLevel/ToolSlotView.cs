using _Project.Code.App.Game.Audio;
using _Project.Code.App.Game.Guardian;
using _Project.Code.Data.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class ToolSlotView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler
    {
        [SerializeField] private ToolKind _kind;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private CanvasGroup _canvasGroup;

        private PrepPhase _prepPhase;
        private LevelView _levelView;
        private GameplayConfig _config;
        private AudioPlayer _audioPlayer;
        private ToolSettings _settings;
        private RectTransform _preview;
        private ToolPlacement _placement;
        private string _labelFormat;
        private int _shownStock = -1;

        [Inject]
        public void Construct(PrepPhase prepPhase, LevelView levelView, GameplayConfig config, AudioPlayer audioPlayer)
        {
            _prepPhase = prepPhase;
            _levelView = levelView;
            _config = config;
            _audioPlayer = audioPlayer;
            _config.TryGetTool(_kind, out _settings);
        }

        private void Awake()
        {
            _labelFormat = _label.text;
        }

        private void Update()
        {
            if (_prepPhase.GetStock(_kind) != _shownStock)
            {
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (_preview == null)
            {
                return;
            }

            _levelView.Discard(_preview);
            _preview = null;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_prepPhase.CanDrag(_kind))
            {
                _audioPlayer.PlayClick();
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_settings == null || !_prepPhase.CanDrag(_kind))
            {
                return;
            }

            _preview = _levelView.SpawnPreview(_settings);
            Follow(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_preview == null)
            {
                return;
            }

            Follow(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_preview == null)
            {
                return;
            }

            Follow(eventData.position);
            if (_prepPhase.TryPlace(_placement, out Watcher watcher))
            {
                _levelView.Attach(_preview, watcher);
            }
            else
            {
                _levelView.Discard(_preview);
            }

            _preview = null;
        }

        private void Follow(Vector2 screenPoint)
        {
            Vector2 point = _levelView.ScreenToLocal(screenPoint);
            _placement = _prepPhase.QueryPlacement(_kind, point, _preview.rect.size, _levelView.QueryBounds());
            _levelView.ShowCandidate(_preview, _placement);
        }

        private void Refresh()
        {
            int count = _prepPhase.GetStock(_kind);
            _shownStock = count;
            _label.text = string.Format(_labelFormat, count);
            _canvasGroup.alpha = count > 0 ? 1f : _config.EmptySlotAlpha;
        }
    }
}