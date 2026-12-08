using UnityEngine;
using UnityEngine.UI;

namespace _Project.Code.App.Game.Spies.Pathfinding
{
    [DisallowMultipleComponent]
    public sealed class EntrancePoint : MonoBehaviour
    {
        [SerializeField] private WalkableTile _connectedTile;
        [SerializeField] private bool _isSpawnEntrance;

        private RectTransform _rectTransform;

        private void Awake()
        {
            if (TryGetComponent(out Graphic marker))
                marker.enabled = false;
        }

        public WalkableTile ConnectedTile => _connectedTile;
        public bool IsSpawnEntrance => _isSpawnEntrance;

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