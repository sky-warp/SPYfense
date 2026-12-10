using System.Collections.Generic;

namespace _Project.Code.App.Game.PauseSystem
{
    public sealed class PauseController
    {
        private readonly IReadOnlyList<IPausable> _pausables;

        public bool IsPaused { get; private set; }

        public PauseController(IReadOnlyList<IPausable> pausables)
        {
            _pausables = pausables;
        }

        public void Pause()
        {
            if (IsPaused)
            {
                return;
            }

            IsPaused = true;
            foreach (IPausable pausable in _pausables)
            {
                pausable.Pause();
            }
        }

        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            IsPaused = false;
            foreach (IPausable pausable in _pausables)
            {
                pausable.Resume();
            }
        }
    }
}