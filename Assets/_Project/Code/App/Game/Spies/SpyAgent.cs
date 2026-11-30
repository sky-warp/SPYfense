using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    [DisallowMultipleComponent]
    public sealed class SpyAgent : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private float _moveSpeed;
        private bool _initialized;

        public Vector2 Position => RectTransform.anchoredPosition;
        public int SpawnOrder { get; private set; }
        public bool IsMoving { get; private set; }

        private RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                    _rectTransform = GetComponent<RectTransform>();
                return _rectTransform;
            }
        }

        public void Initialize(float moveSpeed, int spawnOrder)
        {
            if (moveSpeed <= 0f)
                throw new ArgumentOutOfRangeException(nameof(moveSpeed), "Spy movement speed must be greater than zero.");
            if (spawnOrder < 0)
                throw new ArgumentOutOfRangeException(nameof(spawnOrder), "Spy spawn order must be zero or greater.");

            _moveSpeed = moveSpeed;
            SpawnOrder = spawnOrder;
            _initialized = true;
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
                    RectTransform.anchoredPosition = Vector2.MoveTowards(
                        RectTransform.anchoredPosition,
                        destination,
                        _moveSpeed * Time.deltaTime);
                    await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                }

                RectTransform.anchoredPosition = destination;
            }
            finally
            {
                IsMoving = false;
            }
        }
    }
}
