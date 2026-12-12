using System.Collections.Generic;
using _Project.Code.App.Game.Audio;
using _Project.Code.App.Game.Guardian;
using _Project.Code.Data.Gameplay;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Canvas _rootCanvas;
        [SerializeField] private RectTransform _placedTools;
        [SerializeField] private RectTransform _dragLayer;

        private readonly Vector3[] _corners = new Vector3[4];
        private readonly List<Graphic> _previewGraphics = new();
        private readonly List<Color> _previewColors = new();
        private readonly List<Watcher> _watchers = new();
        private readonly List<RectTransform> _watcherViews = new();
        private readonly List<Vector2> _routePoints = new();
        private readonly List<Image> _patrolDots = new();

        private GameplayConfig _config;
        private GuardConfig _guardConfig;
        private PrepPhase _prepPhase;
        private AudioPlayer _audioPlayer;
        private ToolSettings _guardSettings;
        private ToolPlacement _candidate;
        private bool _hasCandidate;
        private Watcher _routingGuard;
        private RectTransform _routeGhost;
        private RectTransform _patrolDotLayer;
        private int _visibleDotCount;

        [Inject]
        public void Construct(GameplayConfig config, GuardConfig guardConfig, PrepPhase prepPhase, AudioPlayer audioPlayer)
        {
            _config = config;
            _guardConfig = guardConfig;
            _prepPhase = prepPhase;
            _audioPlayer = audioPlayer;
            _config.TryGetTool(ToolKind.Guard, out _guardSettings);
        }

        private void Update()
        {
            if (_routingGuard != null && IsCancelPressed())
            {
                _prepPhase.CancelRoute();
            }

            if (_prepPhase.RoutingGuard != _routingGuard)
            {
                SwitchRouting();
            }

            if (_routingGuard != null)
            {
                TrackRoute();
                return;
            }

            if (_prepPhase.IsFinished && _visibleDotCount > 0)
            {
                ShowPatrolDots();
            }
        }

        private void LateUpdate()
        {
            for (int index = 0; index < _watchers.Count; index++)
            {
                if (_watchers[index].Kind == ToolKind.Guard)
                {
                    SyncView(_watcherViews[index], _watchers[index]);
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (_prepPhase == null || _config == null)
            {
                return;
            }

            foreach (Watcher watcher in _prepPhase.Watchers)
            {
                DrawViewCone(watcher.Cone, QueryGizmoColor(watcher.Kind));
            }

            if (_hasCandidate)
            {
                DrawViewCone(QueryCandidateCone(), QueryGizmoColor(_candidate.Kind));
            }
        }

        public Rect QueryBounds()
        {
            return QueryRect((RectTransform)_rootCanvas.transform);
        }

        public Rect QueryRect(RectTransform target)
        {
            target.GetWorldCorners(_corners);
            Vector2 min = ToLocal(_corners[0]);
            Vector2 max = ToLocal(_corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public Vector2 ScreenToLocal(Vector2 screenPoint)
        {
            Camera eventCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : _rootCanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, eventCamera,
                out Vector2 localPoint);
            return localPoint;
        }

        public Vector2 ToLocal(Vector3 worldPosition)
        {
            Vector3 localPosition = transform.InverseTransformPoint(worldPosition);
            return new Vector2(localPosition.x, localPosition.y);
        }

        public Vector3 ToWorld(Vector2 localPosition)
        {
            return transform.TransformPoint(localPosition);
        }

        public RectTransform SpawnPreview(ToolSettings settings)
        {
            RectTransform preview = Instantiate(settings.Prefab, _dragLayer);
            _previewGraphics.Clear();
            _previewColors.Clear();
            preview.GetComponentsInChildren(true, _previewGraphics);
            foreach (Graphic graphic in _previewGraphics)
            {
                graphic.raycastTarget = false;
                _previewColors.Add(graphic.color);
            }

            _hasCandidate = false;
            return preview;
        }

        public void ShowCandidate(RectTransform preview, ToolPlacement placement)
        {
            preview.position = ToWorld(placement.Position);
            ShowFacing(preview, placement.Kind, placement.Angle);

            if (!_hasCandidate || _candidate.IsValid != placement.IsValid)
            {
                TintPreview(placement.IsValid);
            }

            _candidate = placement;
            _hasCandidate = true;
        }

        public void Attach(RectTransform preview, Watcher watcher)
        {
            preview.SetParent(_placedTools, true);
            _watchers.Add(watcher);
            _watcherViews.Add(preview);
            SyncView(preview, watcher);

            for (int index = 0; index < _previewGraphics.Count; index++)
            {
                _previewGraphics[index].color = _previewColors[index];
            }

            preview
                .DOPunchScale(Vector3.one * _config.PlacePunchScale, _config.PlacePunchDuration)
                .SetLink(preview.gameObject);

            ClearCandidate();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_routingGuard == null || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (_prepPhase.TryConfirmRoute(ScreenToLocal(eventData.position)))
            {
                _audioPlayer.PlayClick();
            }
        }

        public void Discard(RectTransform preview)
        {
            Destroy(preview.gameObject);
            ClearCandidate();
        }

        public bool TryGetCandidateCone(out VisionCone cone)
        {
            cone = default;
            if (!_hasCandidate || !_candidate.IsValid)
            {
                return false;
            }

            cone = QueryCandidateCone();
            return true;
        }

        public void DrawViewCone(VisionCone cone, Color color)
        {
            Gizmos.color = color;
            float firstAngle = cone.Facing - cone.FieldOfView * 0.5f;
            int segments = _config.GizmoSegments;
            Vector3 origin = ToWorld(cone.Origin);
            Vector3 previous = ToWorld(cone.Origin + VisionCone.ToDirection(firstAngle) * cone.Range);
            Gizmos.DrawLine(origin, previous);

            for (int segment = 1; segment <= segments; segment++)
            {
                float angle = firstAngle + cone.FieldOfView * segment / segments;
                Vector3 next = ToWorld(cone.Origin + VisionCone.ToDirection(angle) * cone.Range);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }

            Gizmos.DrawLine(previous, origin);
        }

        private void SwitchRouting()
        {
            if (_routingGuard != null)
            {
                EndRouting();
            }

            _routingGuard = _prepPhase.RoutingGuard;
            if (_routingGuard != null)
            {
                _routeGhost = SpawnPreview(_guardSettings);
            }

            ShowPatrolDots();
        }

        private void EndRouting()
        {
            Discard(_routeGhost);
            _routeGhost = null;
            _routePoints.Clear();

            int index = _watchers.IndexOf(_routingGuard);
            if (index >= 0 && !IsPlaced(_routingGuard))
            {
                Destroy(_watcherViews[index].gameObject);
                _watchers.RemoveAt(index);
                _watcherViews.RemoveAt(index);
            }

            _routingGuard = null;
        }

        private void TrackRoute()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 point = ScreenToLocal(mouse.position.ReadValue());
            ToolPlacement routeEnd = _prepPhase.QueryRoute(point, _routeGhost.rect.size, QueryBounds(), _routePoints);
            ShowCandidate(_routeGhost, routeEnd);
            ShowPatrolDots();
        }

        private bool IsPlaced(Watcher watcher)
        {
            IReadOnlyList<Watcher> placed = _prepPhase.Watchers;
            for (int index = 0; index < placed.Count; index++)
            {
                if (placed[index] == watcher)
                {
                    return true;
                }
            }

            return false;
        }

        private void ShowPatrolDots()
        {
            int dotCount = 0;
            if (!_prepPhase.IsFinished || _routingGuard != null)
            {
                IReadOnlyList<Watcher> placed = _prepPhase.Watchers;
                for (int index = 0; index < placed.Count; index++)
                {
                    if (placed[index] != _routingGuard)
                    {
                        dotCount = PlaceRouteDots(placed[index].PatrolRoute, dotCount);
                    }
                }

                dotCount = PlaceRouteDots(_routePoints, dotCount);
            }

            for (int index = dotCount; index < _visibleDotCount; index++)
            {
                _patrolDots[index].enabled = false;
            }

            _visibleDotCount = dotCount;
        }

        private int PlaceRouteDots(IReadOnlyList<Vector2> route, int dotCount)
        {
            for (int index = 1; index < route.Count; index++)
            {
                if (dotCount == _patrolDots.Count)
                {
                    _patrolDots.Add(CreatePatrolDot());
                }

                Image dot = _patrolDots[dotCount];
                dot.rectTransform.position = ToWorld(route[index]);
                dot.enabled = true;
                dotCount++;
            }

            return dotCount;
        }

        private Image CreatePatrolDot()
        {
            if (_patrolDotLayer == null)
            {
                _patrolDotLayer = new GameObject("PatrolDots", typeof(RectTransform)).GetComponent<RectTransform>();
                _patrolDotLayer.SetParent(_placedTools.parent, false);
                _patrolDotLayer.SetSiblingIndex(_placedTools.GetSiblingIndex());
            }

            Image dot = new GameObject("PatrolDot", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            dot.rectTransform.SetParent(_patrolDotLayer, false);
            dot.rectTransform.sizeDelta = Vector2.one * (_guardConfig.PatrolDotSize * _config.CellSize);
            dot.sprite = _guardConfig.PatrolDotSprite;
            dot.color = _guardConfig.PatrolDotColor;
            dot.raycastTarget = false;
            return dot;
        }

        private VisionCone QueryCandidateCone()
        {
            return _prepPhase.CreateCone(_candidate.Kind, _candidate.Position, _candidate.Angle);
        }

        private Color QueryGizmoColor(ToolKind kind)
        {
            return _config.TryGetTool(kind, out ToolSettings settings) ? settings.GizmoColor : Color.white;
        }

        private void SyncView(RectTransform view, Watcher watcher)
        {
            view.position = ToWorld(watcher.Position);
            view.GetComponent<Image>().color = watcher.IsDisabled ? _guardConfig.KnockedOutColor : Color.white;
            ShowFacing(view, watcher.Kind, watcher.Facing);
        }

        private void ShowFacing(RectTransform view, ToolKind kind, float facing)
        {
            if (_config.TryGetTool(kind, out ToolSettings settings))
            {
                view.GetComponent<Image>().sprite = settings.Sprites.QuerySprite(facing, 0);
            }
        }

        private void TintPreview(bool isValid)
        {
            Color tint = isValid ? _config.ValidColor : _config.InvalidColor;
            for (int index = 0; index < _previewGraphics.Count; index++)
            {
                Color original = _previewColors[index];
                Color tinted = Color.Lerp(original, tint, _config.TintStrength);
                tinted.a = original.a * _config.PreviewAlpha;
                _previewGraphics[index].color = tinted;
            }
        }

        private void ClearCandidate()
        {
            _hasCandidate = false;
            _previewGraphics.Clear();
            _previewColors.Clear();
        }

        private static bool IsCancelPressed()
        {
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.rightButton.wasPressedThisFrame;
        }
    }
}