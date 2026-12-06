using _Project.Code.App.Game.Spies;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel.Messages
{
    public readonly struct LastKnownPositionMessage
    {
        public LastKnownPositionMessage(SpyAgent spy, Vector2 position)
        {
            Spy = spy;
            Position = position;
        }

        public SpyAgent Spy { get; }
        public Vector2 Position { get; }
    }
}