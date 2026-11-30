using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public readonly struct SpySpottedMessage
    {
        public SpySpottedMessage(Vector2 position)
        {
            Position = position;
        }

        public Vector2 Position { get; }
    }
}
