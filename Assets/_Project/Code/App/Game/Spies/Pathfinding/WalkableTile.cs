using UnityEngine;

namespace _Project.Code.App.Game.Spies.Pathfinding
{
    [DisallowMultipleComponent]
    public sealed class WalkableTile : MonoBehaviour
    {
        [SerializeField] private bool _isSpawnPoint;

        private RectTransform _rectTransform;

        public bool IsSpawnPoint => _isSpawnPoint;

        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                    _rectTransform = GetComponent<RectTransform>();

                return _rectTransform;
            }
        }
    }
}