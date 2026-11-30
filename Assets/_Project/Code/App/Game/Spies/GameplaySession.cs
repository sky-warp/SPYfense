using System;
using System.Threading;

namespace _Project.Code.App.Game.Spies
{
    public sealed class GameplaySession : IDisposable
    {
        private readonly CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

        public CancellationToken Token => _cancellationTokenSource.Token;
        public bool IsRunning => !_cancellationTokenSource.IsCancellationRequested;

        public void Stop()
        {
            if (!_cancellationTokenSource.IsCancellationRequested)
                _cancellationTokenSource.Cancel();
        }

        public void Dispose()
        {
            Stop();
            _cancellationTokenSource.Dispose();
        }
    }
}
