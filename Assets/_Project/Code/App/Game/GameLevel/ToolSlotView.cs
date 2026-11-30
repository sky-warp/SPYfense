using System;
using _Project.Code.Data.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class ToolSlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private ToolKind _kind;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private CanvasGroup _canvasGroup;

        private PrepPhase _prepPhase;
        private LevelView _levelView;
        private GameplayConfig _config;
        private ToolSettings _settings;
        private RectTransform _preview;
        private ToolPlacement _placement;
        private Vector2 _lastScreenPoint;
        private float _facing;

        [Inject]
        public void Construct(PrepPhase prepPhase, LevelView levelView, GameplayConfig config)
        {
            _prepPhase = prepPhase;
            _levelView = levelView;
            _config = config;
            _config.TryGetTool(_kind, out _settings);
        }

        private void Start()
        {
            Refresh();
        }

        private void Update()
        {
            if (_preview == null || _kind != ToolKind.Guard)
            {
                return;
            }

            int rotationSteps = ReadRotationSteps();
            if (rotationSteps == 0)
            {
                return;
            }

            _facing = _prepPhase.QueryTurnedFacing(_levelView.ScreenToLocal(_lastScreenPoint), _placement.Angle, rotationSteps);
            Follow(_lastScreenPoint);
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

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_settings == null || !_prepPhase.CanDrag(_kind))
            {
                return;
            }

            _facing = _config.GuardDefaultFacing;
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
            Refresh();
        }

        private void Follow(Vector2 screenPoint)
        {
            _lastScreenPoint = screenPoint;
            Vector2 point = _levelView.ScreenToLocal(screenPoint);
            _placement = _prepPhase.QueryPlacement(_kind, point, _preview.rect.size, _facing, _levelView.QueryBounds());
            _levelView.ShowCandidate(_preview, _placement, _settings.FacingOffset);
        }

        private void Refresh()
        {
            int count = _prepPhase.GetStock(_kind);
            string displayName = _settings != null ? _settings.DisplayName : _kind.ToString();
            _label.text = string.Format(_config.SlotLabelFormat, displayName, count);
            _canvasGroup.alpha = count > 0 ? 1f : _config.EmptySlotAlpha;
        }

        private static int ReadRotationSteps()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return 0;
            }

            int scrollSteps = Math.Sign(mouse.scroll.ReadValue().y);
            return scrollSteps + (mouse.rightButton.wasPressedThisFrame ? 1 : 0);
        }
    }
}
