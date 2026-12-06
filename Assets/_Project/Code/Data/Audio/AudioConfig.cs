using UnityEngine;

namespace _Project.Code.Data.Audio
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "Data/Audio/AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [field: SerializeField] public AudioClip LevelTheme { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float DefaultMusicVolume { get; private set; } = 0.7f;
    }
}