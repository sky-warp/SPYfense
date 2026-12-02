using System;
using System.Collections.Generic;
using _Project.Code.Data.Gameplay;
using Coffee.UIExtensions;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    [RequireComponent(typeof(RawImage))]
    public sealed class FogOfWarView : MonoBehaviour
    {
        private static readonly Color32 FoggedTexel = new(255, 255, 255, 255);
        private static readonly Color32 ClearTexel = new(255, 255, 255, 0);
        private static readonly int FogMistMaskId = Shader.PropertyToID("_FogMistMask");
        private static readonly int FogMistRectId = Shader.PropertyToID("_FogMistRect");
        private static readonly int FogMistLodId = Shader.PropertyToID("_FogMistLod");

        private readonly Vector3[] _corners = new Vector3[4];

        private LevelGrid _grid;
        private LevelView _levelView;
        private GameplayConfig _config;
        private SurveillanceSystem _surveillanceSystem;

        private RawImage _image;
        private Texture2D _texture;
        private Color32[] _coveredTexels;
        private Color32[] _texels;
        private Rect _area;
        private Vector2 _texelSize;
        private UIParticle _mist;

        [Inject]
        public void Construct(LevelGrid grid, LevelView levelView, GameplayConfig config, SurveillanceSystem surveillanceSystem)
        {
            _grid = grid;
            _levelView = levelView;
            _config = config;
            _surveillanceSystem = surveillanceSystem;
        }

        private void Start()
        {
            _area = _levelView.QueryRect((RectTransform)transform);
            float texelLength = _grid.CellSize / _config.FogTexelsPerCell;
            int width = Mathf.Max(1, Mathf.CeilToInt(_area.width / texelLength));
            int height = Mathf.Max(1, Mathf.CeilToInt(_area.height / texelLength));
            _texelSize = new Vector2(_area.width / width, _area.height / height);

            _texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _texels = new Color32[width * height];
            _coveredTexels = CreateCoveredTexels(width, height);

            _image = GetComponent<RawImage>();
            _image.texture = _texture;
            _image.color = _config.FogColor;

            float mistLod = Mathf.Log(_config.FogTexelsPerCell * _config.FogMistEdgeSoftness, 2f);
            Shader.SetGlobalTexture(FogMistMaskId, _texture);
            Shader.SetGlobalFloat(FogMistLodId, Mathf.Max(0f, mistLod));
            _mist = CreateMist();
        }

        private void LateUpdate()
        {
            bool isShown = _surveillanceSystem.IsFogOfWarShown;
            _image.enabled = isShown;
            ShowMist(isShown);
            if (!isShown)
            {
                return;
            }

            Array.Copy(_coveredTexels, _texels, _texels.Length);
            IReadOnlyList<VisionCone> cones = _surveillanceSystem.QueryVisionCones();
            for (int index = 0; index < cones.Count; index++)
            {
                ClearVisibleTexels(cones[index]);
            }

            _texture.SetPixels32(_texels);
            _texture.Apply(true);
            PushMistRect();
        }

        private void OnDestroy()
        {
            Destroy(_texture);
        }

        private UIParticle CreateMist()
        {
            if (_config.FogMistPrefab == null)
            {
                return null;
            }

            UIParticle mist = Instantiate(_config.FogMistPrefab, transform);
            mist.transform.position = _levelView.ToWorld(_area.center);
            mist.scale = _grid.CellSize;

            float margin = _config.FogMistMargin * 2f;
            Vector3 emitterSize = new(_area.width / _grid.CellSize + margin, _area.height / _grid.CellSize + margin, 1f);
            foreach (ParticleSystem system in mist.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.ShapeModule shape = system.shape;
                shape.scale = emitterSize;
            }

            mist.gameObject.SetActive(false);
            return mist;
        }

        private void ShowMist(bool isShown)
        {
            if (_mist != null && _mist.gameObject.activeSelf != isShown)
            {
                _mist.gameObject.SetActive(isShown);
            }
        }

        private void PushMistRect()
        {
            Transform canvasTransform = _image.canvas.rootCanvas.transform;
            _image.rectTransform.GetWorldCorners(_corners);
            Vector3 min = canvasTransform.InverseTransformPoint(_corners[0]);
            Vector3 max = canvasTransform.InverseTransformPoint(_corners[2]);
            Shader.SetGlobalVector(FogMistRectId, new Vector4(min.x, min.y, 1f / (max.x - min.x), 1f / (max.y - min.y)));
        }

        private Color32[] CreateCoveredTexels(int width, int height)
        {
            Color32[] texels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool isRoom = _grid.IsRoom(_grid.CellAt(TexelCenter(x, y)));
                    texels[y * width + x] = isRoom ? ClearTexel : FoggedTexel;
                }
            }

            return texels;
        }

        private void ClearVisibleTexels(VisionCone cone)
        {
            int width = _texture.width;
            int height = _texture.height;
            int xMin = ToTexel(cone.Origin.x - cone.Range - _area.xMin, _texelSize.x, width);
            int xMax = ToTexel(cone.Origin.x + cone.Range - _area.xMin, _texelSize.x, width);
            int yMin = ToTexel(cone.Origin.y - cone.Range - _area.yMin, _texelSize.y, height);
            int yMax = ToTexel(cone.Origin.y + cone.Range - _area.yMin, _texelSize.y, height);

            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    if (cone.CanSee(TexelCenter(x, y), _grid))
                    {
                        _texels[y * width + x] = ClearTexel;
                    }
                }
            }
        }

        private Vector2 TexelCenter(int x, int y)
        {
            return new Vector2(_area.xMin + (x + 0.5f) * _texelSize.x, _area.yMin + (y + 0.5f) * _texelSize.y);
        }

        private static int ToTexel(float offset, float texelLength, int texelCount)
        {
            return Mathf.Clamp(Mathf.FloorToInt(offset / texelLength), 0, texelCount - 1);
        }
    }
}