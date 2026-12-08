using System.Collections.Generic;
using _Project.Code.Data.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    [RequireComponent(typeof(Mask))]
    public sealed class FogOfWarView : Graphic
    {
        private const int VisionMaskStencil = 1;

        [SerializeField] private MaskableGraphic _shade;

        private LevelGrid _grid;
        private LevelView _levelView;
        private GameplayConfig _config;
        private SurveillanceSystem _surveillanceSystem;
        private Material _shadeMaterial;

        [Inject]
        public void Construct(LevelGrid grid, LevelView levelView, GameplayConfig config, SurveillanceSystem surveillanceSystem)
        {
            _grid = grid;
            _levelView = levelView;
            _config = config;
            _surveillanceSystem = surveillanceSystem;
        }

        protected override void Start()
        {
            base.Start();
            if (!Application.isPlaying)
            {
                return;
            }

            _shadeMaterial = StencilMaterial.Add(_shade.material, VisionMaskStencil, StencilOp.Keep,
                CompareFunction.NotEqual, ColorWriteMask.All, VisionMaskStencil, 0);
            _shade.color = _config.FogColor;
            _shade.maskable = false;
            _shade.material = _shadeMaterial;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            bool isShown = IsShown;
            _shade.enabled = isShown;
            if (isShown)
            {
                SetVerticesDirty();
            }
        }

        protected override void OnDestroy()
        {
            StencilMaterial.Remove(_shadeMaterial);
            base.OnDestroy();
        }

        private bool IsShown => _surveillanceSystem != null && _surveillanceSystem.IsFogOfWarEnabled;

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (!IsShown)
            {
                return;
            }

            Matrix4x4 levelToLocal = rectTransform.worldToLocalMatrix * _levelView.transform.localToWorldMatrix;
            AddRoom(vertices, levelToLocal);
            IReadOnlyList<VisionCone> cones = _surveillanceSystem.QueryVisionCones();
            for (int index = 0; index < cones.Count; index++)
            {
                AddCone(vertices, cones[index], levelToLocal);
            }

            if (_levelView.TryGetCandidateCone(out VisionCone candidateCone))
            {
                AddCone(vertices, candidateCone, levelToLocal);
            }
        }

        private void AddRoom(VertexHelper vertices, Matrix4x4 levelToLocal)
        {
            Rect room = _grid.RoomRect;
            int firstIndex = vertices.currentVertCount;
            AddVertex(vertices, levelToLocal, room.min);
            AddVertex(vertices, levelToLocal, new Vector2(room.xMin, room.yMax));
            AddVertex(vertices, levelToLocal, room.max);
            AddVertex(vertices, levelToLocal, new Vector2(room.xMax, room.yMin));
            vertices.AddTriangle(firstIndex, firstIndex + 1, firstIndex + 2);
            vertices.AddTriangle(firstIndex + 2, firstIndex + 3, firstIndex);
        }

        private void AddCone(VertexHelper vertices, VisionCone cone, Matrix4x4 levelToLocal)
        {
            int rayCount = Mathf.CeilToInt(cone.FieldOfView / _config.FogRayAngle);
            float firstAngle = cone.Facing - cone.FieldOfView * 0.5f;
            int originIndex = vertices.currentVertCount;
            AddVertex(vertices, levelToLocal, cone.Origin);

            for (int ray = 0; ray <= rayCount; ray++)
            {
                float angle = firstAngle + cone.FieldOfView * ray / rayCount;
                AddVertex(vertices, levelToLocal, cone.QueryReach(angle, _grid));
                if (ray > 0)
                {
                    vertices.AddTriangle(originIndex, originIndex + ray, originIndex + ray + 1);
                }
            }
        }

        private void AddVertex(VertexHelper vertices, Matrix4x4 levelToLocal, Vector2 point)
        {
            vertices.AddVert(levelToLocal.MultiplyPoint3x4(point), color, Vector4.zero);
        }
    }
}