using System;
using UnityEngine;

namespace _Project.Code.Data.Gameplay
{
    [Serializable]
    public sealed class FacingSprites
    {
        [field: SerializeField] public Sprite[] Left { get; private set; }
        [field: SerializeField] public Sprite[] Right { get; private set; }
        [field: SerializeField] public Sprite[] Down { get; private set; }
        [field: SerializeField] public Sprite[] Up { get; private set; }

        public Sprite QuerySprite(float facing, int frame)
        {
            Sprite[] frames = QueryFrames(facing);
            return frames.Length == 0 ? null : frames[frame % frames.Length];
        }

        private Sprite[] QueryFrames(float facing)
        {
            int quarterTurns = Mathf.RoundToInt(Mathf.Repeat(facing, 360f) / 90f) % 4;
            return quarterTurns switch
            {
                0 => Right,
                1 => Up,
                2 => Left,
                _ => Down
            };
        }
    }
}