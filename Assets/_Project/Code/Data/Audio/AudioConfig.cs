using FMODUnity;
using UnityEngine;

namespace _Project.Code.Data.Audio
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "Data/Audio/AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [field: SerializeField] public EventReference LevelTheme { get; private set; }
        [field: SerializeField] public string PrepPhaseEndsParameter { get; private set; } = "PrepPhaseEnds";
        [field: SerializeField] public string GamePausedParameter { get; private set; } = "Game Paused";
        [field: SerializeField] public string MusicVcaPath { get; private set; } = "vca:/Music";
        [field: SerializeField, Range(0f, 1f)] public float DefaultMusicVolume { get; private set; } = 0.7f;
    }
}