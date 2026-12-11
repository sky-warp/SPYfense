using System;
using System.Collections.Generic;
using _Project.Code.Data.Gameplay;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class LevelProgress
    {
        private readonly IReadOnlyList<LevelConfig> _levels;
        private readonly Dictionary<ToolKind, int> _carriedStock = new();

        private int _levelIndex;
        private bool _isTutorialSeen;

        public LevelConfig Current => _levels[_levelIndex];
        public bool IsTutorialPending => _levelIndex == 0 && !_isTutorialSeen;
        public IReadOnlyDictionary<ToolKind, int> CarriedStock => _carriedStock;

        public LevelProgress(IReadOnlyList<LevelConfig> levels)
        {
            if (levels == null || levels.Count == 0)
            {
                throw new ArgumentException("The game needs at least one level.", nameof(levels));
            }

            _levels = levels;
        }

        public void MarkTutorialSeen()
        {
            _isTutorialSeen = true;
        }

        public bool TryAdvance(IReadOnlyDictionary<ToolKind, int> pickedUpStock)
        {
            if (_levelIndex >= _levels.Count - 1)
            {
                return false;
            }

            _levelIndex++;
            _carriedStock.Clear();
            foreach (KeyValuePair<ToolKind, int> pickedUp in pickedUpStock)
            {
                _carriedStock[pickedUp.Key] = pickedUp.Value;
            }

            return true;
        }

        public void Reset()
        {
            _levelIndex = 0;
            _carriedStock.Clear();
        }
    }
}