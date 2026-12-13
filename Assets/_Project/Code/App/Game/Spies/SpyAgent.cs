using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.Data.Spies;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Code.App.Game.Spies
{
    [DisallowMultipleComponent]
    public sealed class SpyAgent : MonoBehaviour, IPausable
    {
        [SerializeField] private Image _body;
        [SerializeField] private Image _healthBar;

        private RectTransform _rectTransform;
        private Graphic[] _graphics;
        private SpyAnimation _animation;
        private Vector2 _lastPosition;
        private float _moveSpeed;
        private float _speedMultiplier = 1f;
        private float _stunTimeLeft;
        private float _startleTimeLeft;
        private float _startleCooldownLeft;
        private float _sightTimeLeft;
        private float _abilityCooldown;
        private float _abilityCooldownLeft;
        private float _abilityPoseDuration;
        private float _abilityPoseTimeLeft;
        private float _corpseDuration;
        private float _corpseTimeLeft;
        private int _shotsToKill;
        private int _shotsLeft;
        private Color _woundedHealthBarColor;
        private bool _initialized;
        private bool _isPaused;

        public event Action<SpyAgent> Killed;

        public SpyType Type { get; private set; }
        public float AbilityDuration { get; private set; }
        public Vector2 Position => RectTransform.anchoredPosition;
        public float MoveSpeed => _moveSpeed;
        public bool IsMoving { get; private set; }
        public bool IsSpotted { get; private set; }
        public bool IsRevealed { get; private set; } = true;
        public bool IsDead { get; private set; }
        public bool IsCarrying { get; set; }
        public bool IsFleeing { get; private set; }
        public Vector2 Threat { get; private set; }
        public Vector2 LastSeenPosition { get; private set; }
        public int FleeSteps { get; private set; }
        public bool IsInSight => _sightTimeLeft > 0f;
        public bool IsStunned => _stunTimeLeft > 0f;
        public bool IsStartled => _startleTimeLeft > 0f;
        public Sprite LastKnownSprite => _animation?.LastKnownSprite;

        private RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                    _rectTransform = GetComponent<RectTransform>();
                return _rectTransform;
            }
        }

        private void Update()
        {
            if (!_isPaused)
            {
                _stunTimeLeft = Mathf.Max(0f, _stunTimeLeft - Time.deltaTime);
                _startleTimeLeft = Mathf.Max(0f, _startleTimeLeft - Time.deltaTime);
                _startleCooldownLeft = Mathf.Max(0f, _startleCooldownLeft - Time.deltaTime);
                _sightTimeLeft = Mathf.Max(0f, _sightTimeLeft - Time.deltaTime);
                _abilityCooldownLeft = Mathf.Max(0f, _abilityCooldownLeft - Time.deltaTime);
                _abilityPoseTimeLeft = Mathf.Max(0f, _abilityPoseTimeLeft - Time.deltaTime);
                _corpseTimeLeft = Mathf.Max(0f, _corpseTimeLeft - Time.deltaTime);
            }

            if (IsDead && _corpseTimeLeft <= 0f)
            {
                gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (_isPaused || _animation == null || IsDead)
            {
                return;
            }

            Vector2 position = Position;
            ShowFrame(_animation.Advance(position - _lastPosition, Time.deltaTime, IsStunned, IsStartled,
                IsCarrying, _abilityPoseTimeLeft > 0f));
            _lastPosition = position;
        }

        public void Initialize(SpyConfig config, float cellSize)
        {
            if (config.MoveSpeed <= 0f)
                throw new ArgumentOutOfRangeException(nameof(config),
                    "Spy movement speed must be greater than zero.");

            if (config.ShotsToKill < 1)
                throw new ArgumentOutOfRangeException(nameof(config), "Spy must need at least one shot to die.");

            if (cellSize <= 0f)
                throw new ArgumentOutOfRangeException(nameof(cellSize), "Cell size must be greater than zero.");

            Type = config.Type;
            AbilityDuration = config.AbilityDuration;
            _abilityCooldown = config.AbilityCooldown;
            _abilityPoseDuration = config.AbilityPoseDuration;
            _moveSpeed = config.MoveSpeed * cellSize;
            _shotsToKill = config.ShotsToKill;
            _shotsLeft = config.ShotsToKill;
            _woundedHealthBarColor = config.WoundedHealthBarColor;
            _corpseDuration = config.CorpseDuration;
            FleeSteps = config.FleeSteps;
            _animation = new SpyAnimation(config.FacingLeft, config.FacingRight, config.FacingDown, config.FacingUp,
                config.RunFrameRate);
            _lastPosition = Position;

            ShowFrame(_animation.StandingSprite);
            RefreshHealthBar();
            _initialized = true;
        }

        public void PlaceAt(Vector2 position)
        {
            RectTransform.anchoredPosition = position;
            _lastPosition = position;
        }

        public void SetSpotted(bool isSpotted, bool isThreatened, float speedMultiplier, float startleDuration,
            float startleCooldown)
        {
            IsSpotted = isSpotted;
            _speedMultiplier = isSpotted ? speedMultiplier : 1f;
            if (isSpotted && _startleCooldownLeft <= 0f)
            {
                _startleTimeLeft = startleDuration;
                _startleCooldownLeft = startleCooldown;
                IsFleeing = isThreatened && !IsCarrying;
            }
        }

        public void MarkSeen(Vector2 position, Vector2 viewer, float lostSightDelay)
        {
            LastSeenPosition = position;
            Threat = viewer;
            _sightTimeLeft = lostSightDelay;
        }

        public void StopFleeing()
        {
            IsFleeing = false;
        }

        public bool TryUseAbility()
        {
            if (_abilityCooldownLeft > 0f || IsStunned || IsCarrying)
            {
                return false;
            }

            _abilityCooldownLeft = _abilityCooldown;
            _abilityPoseTimeLeft = _abilityPoseDuration;
            return true;
        }

        public void Stun(float duration)
        {
            _stunTimeLeft = Mathf.Max(_stunTimeLeft, duration);
        }

        public void Pause()
        {
            _isPaused = true;
        }

        public void Resume()
        {
            _isPaused = false;
        }

        public void TakeShot()
        {
            _shotsLeft--;
            _healthBar.color = _woundedHealthBarColor;
            RefreshHealthBar();
            if (_shotsLeft <= 0)
                Kill();
        }

        public void Kill()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            _corpseTimeLeft = _corpseDuration;
            Reveal(true);
            _healthBar.enabled = false;
            ShowFrame(_animation.DeadSprite);
            Killed?.Invoke(this);
        }

        public void Reveal(bool isRevealed)
        {
            if (_graphics != null && IsRevealed == isRevealed)
                return;

            _graphics ??= GetComponentsInChildren<Graphic>(true);
            IsRevealed = isRevealed;
            foreach (Graphic graphic in _graphics)
                graphic.enabled = isRevealed;
        }

        public async UniTask MoveAlongAsync(IReadOnlyList<Vector2> waypoints, CancellationToken cancellationToken)
        {
            if (!_initialized)
                throw new InvalidOperationException("SpyAgent must be initialized before it can move.");

            IsMoving = true;

            try
            {
                foreach (Vector2 waypoint in waypoints)
                    await MoveToAsync(waypoint, cancellationToken);
            }
            finally
            {
                IsMoving = false;
            }
        }

        public async UniTask MoveToAsync(Vector2 destination, CancellationToken cancellationToken)
        {
            if (!_initialized)
                throw new InvalidOperationException("SpyAgent must be initialized before it can move.");

            IsMoving = true;
            try
            {
                while ((RectTransform.anchoredPosition - destination).sqrMagnitude > 0.01f)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (IsDead)
                        throw new OperationCanceledException("Spy was neutralized.");

                    if (!IsStunned && !IsStartled && !_isPaused)
                        RectTransform.anchoredPosition = Vector2.MoveTowards(
                            RectTransform.anchoredPosition,
                            destination,
                            _moveSpeed * _speedMultiplier * Time.deltaTime);

                    await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                }

                RectTransform.anchoredPosition = destination;
            }
            finally
            {
                IsMoving = false;
            }
        }

        private void ShowFrame(Sprite frame)
        {
            if (frame != null)
            {
                _body.sprite = frame;
            }
        }

        private void RefreshHealthBar()
        {
            _healthBar.fillAmount = (float)_shotsLeft / _shotsToKill;
        }
    }
}