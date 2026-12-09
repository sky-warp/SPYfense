using System;
using System.Collections.Generic;
using _Project.Code.Data.Gameplay;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelProgress
    {
        private readonly IReadOnlyList<LevelConfig> _levels;

        private int _levelIndex;
        private bool _isTutorialSeen;

        public LevelProgress(IReadOnlyList<LevelConfig> levels)
        {
            if (levels == null || levels.Count == 0)
            {
                throw new ArgumentException("The game needs at least one level.", nameof(levels));
            }

            _levels = levels;
        }

        public LevelConfig Current => _levels[_levelIndex];
        public bool IsTutorialPending => _levelIndex == 0 && !_isTutorialSeen;

        public void MarkTutorialSeen()
        {
            _isTutorialSeen = true;
        }

        public bool TryAdvance()
        {
            if (_levelIndex >= _levels.Count - 1)
            {
                return false;
            }

            _levelIndex++;
            return true;
        }

        public void Reset()
        {
            _levelIndex = 0;
        }
    }
}