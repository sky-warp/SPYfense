using FMODUnity;
using UnityEngine;

namespace _Project.Code.Data.Audio
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "Data/Audio/AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [field: SerializeField] public EventReference LevelTheme { get; private set; }
        [field: SerializeField] public EventReference FinaleTheme { get; private set; }
        [field: SerializeField] public EventReference ClickSound { get; private set; }
        [field: SerializeField] public EventReference ScanSound { get; private set; }
        [field: SerializeField] public string PrepPhaseEndsParameter { get; private set; }
        [field: SerializeField] public string GamePausedParameter { get; private set; }
        [field: SerializeField] public string MusicVcaPath { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float DefaultMusicVolume { get; private set; }
    }
}