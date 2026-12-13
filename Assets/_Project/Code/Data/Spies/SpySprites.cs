using System;
using UnityEngine;

namespace _Project.Code.Data.Spies
{
    [Serializable]
    public struct SpySprites
    {
        [field: SerializeField] public Sprite[] Run { get; private set; }
        [field: SerializeField] public Sprite Spotted { get; private set; }
        [field: SerializeField] public Sprite Stunned { get; private set; }
        [field: SerializeField] public Sprite LastKnown { get; private set; }
        [field: SerializeField] public Sprite Dead { get; private set; }
        [field: SerializeField] public Sprite[] Carry { get; private set; }
        [field: SerializeField] public Sprite[] Ability { get; private set; }
    }
}