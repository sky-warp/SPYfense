using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.PauseSystem;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Code.App.Game.Spies
{
    [DisallowMultipleComponent]
    public sealed class SpyAgent : MonoBehaviour, IPausable
    {
        [SerializeField] private Image _healthBar;

        private RectTransform _rectTransform;
        private Graphic[] _graphics;
        private float _moveSpeed;
        private float _speedMultiplier = 1f;
        private float _stunTimeLeft;
        private int _shotsToKill;
        private int _shotsLeft;
        private Color _woundedHealthBarColor;
        private bool _initialized;
        private bool _isPaused;

        public event Action<SpyAgent> Killed;

        private void Update()
        {
            if (!_isPaused)
            {
                _stunTimeLeft = Mathf.Max(0f, _stunTimeLeft - Time.deltaTime);
            }
        }

        public Vector2 Position => RectTransform.anchoredPosition;
        public float MoveSpeed => _moveSpeed;
        public bool IsMoving { get; private set; }
        public bool IsSpotted { get; private set; }
        public bool IsRevealed { get; private set; } = true;
        public bool IsDead { get; private set; }
        public bool IsStunned => _stunTimeLeft > 0f;

        private RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                    _rectTransform = GetComponent<RectTransform>();
                return _rectTransform;
            }
        }

        public void Initialize(float moveSpeed, int shotsToKill, Color woundedHealthBarColor)
        {
            if (moveSpeed <= 0f)
                throw new ArgumentOutOfRangeException(nameof(moveSpeed),
                    "Spy movement speed must be greater than zero.");

            if (shotsToKill < 1)
                throw new ArgumentOutOfRangeException(nameof(shotsToKill), "Spy must need at least one shot to die.");

            _moveSpeed = moveSpeed;
            _shotsToKill = shotsToKill;
            _shotsLeft = shotsToKill;
            _woundedHealthBarColor = woundedHealthBarColor;
            RefreshHealthBar();
            _initialized = true;
        }

        public void SetSpotted(bool isSpotted, float speedMultiplier)
        {
            IsSpotted = isSpotted;
            _speedMultiplier = isSpotted ? speedMultiplier : 1f;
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
            gameObject.SetActive(false);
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
                    
                    if (!IsStunned && !_isPaused)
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

        private void RefreshHealthBar()
        {
            _healthBar.fillAmount = (float)_shotsLeft / _shotsToKill;
        }
    }
}