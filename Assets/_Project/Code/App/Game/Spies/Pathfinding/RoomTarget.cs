using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.App.Game.Spies.Pathfinding
{
    [DisallowMultipleComponent]
    public sealed class RoomTarget : MonoBehaviour
    {
        [SerializeField] private WalkableTile[] _accessTiles;

        private RectTransform _rectTransform;

        public IReadOnlyList<WalkableTile> AccessTiles => _accessTiles;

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
