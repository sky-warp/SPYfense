using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public readonly struct LastKnownPositionMessage
    {
        public LastKnownPositionMessage(Vector2 position)
        {
            Position = position;
        }

        public Vector2 Position { get; }
    }
}
