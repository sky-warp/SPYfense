using System.Collections.Generic;
using _Project.Code.Data.Gameplay;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelView : MonoBehaviour
    {
        [SerializeField] private Canvas _rootCanvas;
        [SerializeField] private RectTransform _tileContainer;
        [SerializeField] private RectTransform _targetRoom;
        [SerializeField] private RectTransform _placedTools;
        [SerializeField] private RectTransform _dragLayer;

        private readonly Vector3[] _corners = new Vector3[4];
        private readonly List<Graphic> _previewGraphics = new();
        private readonly List<Color> _previewColors = new();

        private GameplayConfig _config;
        private PrepPhase _prepPhase;
        private ToolPlacement _candidate;
        private bool _hasCandidate;

        [Inject]
        public void Construct(GameplayConfig config, PrepPhase prepPhase)
        {
            _config = config;
            _prepPhase = prepPhase;
        }

        public IReadOnlyList<Vector2> QueryTileCenters()
        {
            List<Vector2> centers = new(_tileContainer.childCount);
            foreach (Transform child in _tileContainer)
            {
                if (child.gameObject.activeSelf && child is RectTransform tile)
                {
                    centers.Add(ToLocal(tile.TransformPoint(tile.rect.center)));
                }
            }

            return centers;
        }

        public Rect QueryRoomRect()
        {
            return QueryRect(_targetRoom);
        }

        public Rect QueryBounds()
        {
            return QueryRect((RectTransform)_rootCanvas.transform);
        }

        public Vector2 ScreenToLocal(Vector2 screenPoint)
        {
            Camera eventCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _rootCanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, eventCamera, out Vector2 localPoint);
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
                _previewColors.Add(graphic.color);
            }

            _hasCandidate = false;
            return preview;
        }

        public void ShowCandidate(RectTransform preview, ToolPlacement placement, float facingOffset)
        {
            preview.position = ToWorld(placement.Position);
            preview.localRotation = Quaternion.Euler(0f, 0f, placement.Angle + facingOffset);

            if (!_hasCandidate || _candidate.IsValid != placement.IsValid)
            {
                TintPreview(placement.IsValid);
            }

            _candidate = placement;
            _hasCandidate = true;
        }

        public void Attach(RectTransform preview, ToolPlacement placement, float facingOffset)
        {
            preview.SetParent(_placedTools, true);
            preview.position = ToWorld(placement.Position);
            preview.localRotation = Quaternion.Euler(0f, 0f, placement.Angle + facingOffset);

            for (int index = 0; index < _previewGraphics.Count; index++)
            {
                _previewGraphics[index].color = _previewColors[index];
            }

            preview
                .DOPunchScale(Vector3.one * _config.PlacePunchScale, _config.PlacePunchDuration)
                .SetLink(preview.gameObject);

            ClearCandidate();
        }

        public void Discard(RectTransform preview)
        {
            Destroy(preview.gameObject);
            ClearCandidate();
        }

        private void OnDrawGizmos()
        {
            if (_prepPhase == null || _config == null)
            {
                return;
            }

            Gizmos.color = _config.CameraGizmoColor;
            foreach (ToolPlacement placement in _prepPhase.Placed)
            {
                if (placement.Kind == ToolKind.Camera)
                {
                    DrawViewCone(placement);
                }
            }

            if (_hasCandidate && _candidate.Kind == ToolKind.Camera)
            {
                DrawViewCone(_candidate);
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

        private Rect QueryRect(RectTransform target)
        {
            target.GetWorldCorners(_corners);
            Vector2 min = ToLocal(_corners[0]);
            Vector2 max = ToLocal(_corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void DrawViewCone(ToolPlacement placement)
        {
            float range = _config.CameraRange * _config.CellSize;
            float firstAngle = placement.Angle - _config.CameraFieldOfView * 0.5f;
            int segments = _config.CameraGizmoSegments;
            Vector3 origin = ToWorld(placement.Position);
            Vector3 previous = ToWorld(placement.Position + Direction(firstAngle) * range);
            Gizmos.DrawLine(origin, previous);

            for (int segment = 1; segment <= segments; segment++)
            {
                float angle = firstAngle + _config.CameraFieldOfView * segment / segments;
                Vector3 next = ToWorld(placement.Position + Direction(angle) * range);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }

            Gizmos.DrawLine(previous, origin);
        }

        private static Vector2 Direction(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
