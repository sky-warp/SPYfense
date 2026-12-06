using System;
using UnityEngine;

namespace _Project.Code.Data.Spies
{
    [Serializable]
    public struct SpySprites
    {
        public SpySprites(Sprite[] run, Sprite spotted, Sprite stunned)
        {
            Run = run;
            Spotted = spotted;
            Stunned = stunned;
        }

        [field: SerializeField] public Sprite[] Run { get; private set; }
        [field: SerializeField] public Sprite Spotted { get; private set; }
        [field: SerializeField] public Sprite Stunned { get; private set; }
    }
}