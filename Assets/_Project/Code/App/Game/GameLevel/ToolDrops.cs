using System;
using System.Collections.Generic;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using VContainer.Unity;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class ToolDrops : IInitializable, IDisposable, IPausable
    {
        private const int JumpCount = 1;

        private readonly GameplayConfig _config;
        private readonly LevelGrid _grid;
        private readonly LevelView _levelView;
        private readonly CoreAvatarView _avatar;
        private readonly PrepPhase _prepPhase;
        private readonly SpyWaveSpawner _spyWaveSpawner;
        private readonly List<(ToolKind Kind, Transform View)> _drops = new();

        public ToolDrops(
            GameplayConfig config,
            LevelGrid grid,
            LevelView levelView,
            CoreAvatarView avatar,
            PrepPhase prepPhase,
            SpyWaveSpawner spyWaveSpawner)
        {
            _config = config;
            _grid = grid;
            _levelView = levelView;
            _avatar = avatar;
            _prepPhase = prepPhase;
            _spyWaveSpawner = spyWaveSpawner;
        }

        public void Initialize()
        {
            _spyWaveSpawner.SpySpawned += OnSpySpawned;
        }

        public void Dispose()
        {
            _spyWaveSpawner.SpySpawned -= OnSpySpawned;
        }

        public void Pause()
        {
            DOTween.Pause(this);
        }

        public void Resume()
        {
            DOTween.Play(this);
        }

        public bool TryPickUp(Vector2 point)
        {
            float clickRadius = _config.InteractRadius * _grid.CellSize;
            float reach = _config.DropPickUpReach * _grid.CellSize;
            Vector2 avatarPosition = _levelView.ToLocal(_avatar.transform.position);

            for (int index = 0; index < _drops.Count; index++)
            {
                (ToolKind kind, Transform view) = _drops[index];
                Vector2 position = view.localPosition;
                if (IsWithin(point, position, clickRadius) && IsWithin(avatarPosition, position, reach))
                {
                    _drops.RemoveAt(index);
                    Object.Destroy(view.gameObject);
                    _prepPhase.AddStock(kind);
                    return true;
                }
            }

            return false;
        }

        private void OnSpySpawned(SpyAgent spy)
        {
            spy.Killed += OnSpyKilled;
        }

        private void OnSpyKilled(SpyAgent spy)
        {
            spy.Killed -= OnSpyKilled;

            ToolSettings[] tools = _config.Tools;
            if (tools.Length == 0 || Random.value >= _config.DropChance)
            {
                return;
            }

            Spawn(tools[Random.Range(0, tools.Length)], _levelView.ToLocal(spy.transform.position));
        }

        private void Spawn(ToolSettings tool, Vector2 origin)
        {
            RectTransform view = Object.Instantiate(tool.Prefab, _levelView.transform);
            view.localPosition = origin;
            view.localRotation = Quaternion.identity;
            view.sizeDelta = Vector2.one * (_config.DropSize * _grid.CellSize);
            if (tool.DropSprite != null)
            {
                view.GetComponent<Image>().sprite = tool.DropSprite;
            }

            Vector2 halfExtents = view.sizeDelta * 0.5f;
            Vector2 scatter = Random.insideUnitCircle * (_config.DropScatter * _grid.CellSize);
            Vector2 landing = _grid.QueryLanding(origin, scatter, halfExtents);

            view
                .DOLocalJump(landing, _config.DropJumpPower * _grid.CellSize, JumpCount, _config.DropJumpDuration)
                .SetId(this)
                .SetLink(view.gameObject);

            _drops.Add((tool.Kind, view));
        }

        private static bool IsWithin(Vector2 first, Vector2 second, float distance)
        {
            return (first - second).sqrMagnitude <= distance * distance;
        }
    }
}