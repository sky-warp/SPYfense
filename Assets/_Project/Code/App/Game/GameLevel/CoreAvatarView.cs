using System;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.Data.Gameplay;
using MessagePipe;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class CoreAvatarView : MonoBehaviour, IPausable
    {
        [SerializeField] private Image _image;

        public bool IsInRoom => _grid.IsRoom(_grid.CellAt(_levelView.ToLocal(transform.position)));

        private LevelGrid _grid;
        private LevelView _levelView;
        private GameplayConfig _config;
        private ISubscriber<StartLevelMessage> _startLevelSubscriber;
        private IDisposable _startLevelSubscription;
        private bool _isLevelStarted;
        private bool _isPaused;
        private float _scanTimeLeft;
        private FacingSprites _pose;
        private float _poseTimeLeft;
        private float _facing;
        private float _walkTime;

        [Inject]
        public void Construct(LevelGrid grid, LevelView levelView, GameplayConfig config,
            ISubscriber<StartLevelMessage> startLevelSubscriber)
        {
            _grid = grid;
            _levelView = levelView;
            _config = config;
            _startLevelSubscriber = startLevelSubscriber;
            transform.position = levelView.ToWorld(grid.RoomRect.center);
            _facing = config.AvatarStartFacing;
            Animate(false);
        }

        private void Start()
        {
            _config.AvatarMoveInput.Enable();
            _startLevelSubscription = _startLevelSubscriber.Subscribe(_ => _isLevelStarted = true);
        }

        private void OnDestroy()
        {
            _startLevelSubscription?.Dispose();
            _config.AvatarMoveInput.Disable();
        }

        private void Update()
        {
            if (!_isLevelStarted || _isPaused)
            {
                return;
            }

            _scanTimeLeft = Mathf.Max(0f, _scanTimeLeft - Time.deltaTime);
            _poseTimeLeft = Mathf.Max(0f, _poseTimeLeft - Time.deltaTime);

            float cellSize = _grid.CellSize;
            float step = _config.AvatarSpeed * cellSize * Time.deltaTime;

            Vector2 position = _levelView.ToLocal(transform.position);
            Vector2 offset = _config.AvatarMoveInput.ReadValue<Vector2>() * step;

            if (offset != Vector2.zero)
            {
                Vector2 halfExtents = new(_config.AvatarHalfSize * cellSize, _config.AvatarHalfSize * cellSize);

                position = _grid.Slide(position, position + offset, halfExtents);
                transform.position = _levelView.ToWorld(position);
            }

            TurnTowardsCursor(position);
            Animate(offset != Vector2.zero);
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

            if (_scanTimeLeft > 0f)
            {
                return new VisionCone(position, _facing, _config.ScanFieldOfView, _config.ScanRange * _grid.CellSize,
                    _config.ScanSeesThroughWalls);
            }

            return new VisionCone(position, _facing, _config.AvatarFieldOfView,
                _config.AvatarViewRange * _grid.CellSize);
        }

        public void Scan(float duration)
        {
            _scanTimeLeft = duration;
        }

        public void ShowPose(AbilitySettings ability)
        {
            _pose = ability.Pose;
            _poseTimeLeft = ability.PoseDuration;
        }

        public void Pause()
        {
            _isPaused = true;
        }

        public void Resume()
        {
            _isPaused = false;
        }

        private void TurnTowardsCursor(Vector2 position)
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            Vector2 toCursor = _levelView.ScreenToLocal(pointer.position.ReadValue()) - position;
            if (toCursor.magnitude <= _config.AvatarAimDeadZone * _grid.CellSize)
            {
                return;
            }

            TurnTowards(toCursor);
        }

        private void TurnTowards(Vector2 direction)
        {
            float desiredFacing = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _facing = Mathf.MoveTowardsAngle(_facing, desiredFacing, _config.AvatarTurnSpeed * Time.deltaTime);
        }

        private void Animate(bool isWalking)
        {
            _walkTime = isWalking ? _walkTime + Time.deltaTime : 0f;
            int frame = (int)(_walkTime * _config.AvatarWalkFrameRate);
            Sprite poseSprite = _poseTimeLeft > 0f ? _pose.QuerySprite(_facing, frame) : null;
            _image.sprite = poseSprite != null ? poseSprite : _config.AvatarSprites.QuerySprite(_facing, frame);
        }
    }
}