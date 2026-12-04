using System;
using System.Threading;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    public sealed class GameplaySession : IDisposable
    {
        private const float PausedTimeScale = 0f;
        private const float RunningTimeScale = 1f;

        private readonly CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

        public CancellationToken Token => _cancellationTokenSource.Token;
        public bool IsRunning => !_cancellationTokenSource.IsCancellationRequested;
        public bool IsPaused { get; private set; }

        public void Stop()
        {
            if (!_cancellationTokenSource.IsCancellationRequested)
                _cancellationTokenSource.Cancel();
        }

        public void SetPaused(bool isPaused)
        {
            IsPaused = isPaused;
            Time.timeScale = isPaused ? PausedTimeScale : RunningTimeScale;
        }

        public void Dispose()
        {
            Stop();
            SetPaused(false);
            _cancellationTokenSource.Dispose();
        }
    }
}