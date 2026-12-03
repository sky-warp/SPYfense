using System;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class CoreAvatarView : MonoBehaviour
    {
        private LevelGrid _grid;
        private LevelView _levelView;
        private GameplayConfig _config;
        private ISubscriber<StartLevelMessage> _startLevelSubscriber;
        private IDisposable _startLevelSubscription;
        private bool _isFollowing;
        private float _scanEndTime;

        [Inject]
        public void Construct(LevelGrid grid, LevelView levelView, GameplayConfig config,
            ISubscriber<StartLevelMessage> startLevelSubscriber)
        {
            _grid = grid;
            _levelView = levelView;
            _config = config;
            _startLevelSubscriber = startLevelSubscriber;
        }

        private void Start()
        {
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => _isFollowing = true);
        }

        private void OnDestroy()
        {
            _startLevelSubscription?.Dispose();
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;

            if (!_isFollowing || pointer == null)
            {
                return;
            }

            float cellSize = _grid.CellSize;

            Vector2 position = _levelView.ToLocal(transform.position);
            Vector2 cursor = _levelView.ScreenToLocal(pointer.position.ReadValue());
            Vector2 toCursor = cursor - position;

            if (toCursor.magnitude <= _config.AvatarStopDistance * cellSize)
            {
                return;
            }

            Vector2 target = Vector2.MoveTowards(position, cursor, _config.AvatarSpeed * cellSize * Time.deltaTime);
            Vector2 halfExtents = new(_config.AvatarHalfSize * cellSize, _config.AvatarHalfSize * cellSize);

            transform.position = _levelView.ToWorld(_grid.Slide(position, target, halfExtents));

            TurnTowards(toCursor);
        }

        private void OnDrawGizmos()
        {
            if (_grid == null || _levelView == null || _config == null)
            {
                return;
            }

            _levelView.DrawViewCone(QueryCone(), _config.AvatarGizmoColor);
        }

        public VisionCone QueryCone()
        {
            Vector2 position = _levelView.ToLocal(transform.position);
            float facing = transform.localEulerAngles.z - _config.AvatarFacingOffset;

            if (Time.time < _scanEndTime)
            {
                return new VisionCone(position, facing, _config.ScanFieldOfView, _config.ScanRange * _grid.CellSize,
                    _config.ScanSeesThroughWalls);
            }

            return new VisionCone(position, facing, _config.AvatarFieldOfView,
                _config.AvatarViewRange * _grid.CellSize);
        }

        public void Scan(float duration)
        {
            _scanEndTime = Time.time + duration;
        }

        private void TurnTowards(Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + _config.AvatarFacingOffset;

            Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, targetRotation,
                _config.AvatarTurnSpeed * Time.deltaTime);
        }
    }
}