using _Project.Code.App.Game.PauseSystem;
using _Project.Code.Data.Audio;
using UnityEngine;

namespace _Project.Code.App.Game.Audio
{
    public sealed class MusicPlayer : IPausable
    {
        private const string VolumeKey = "MusicVolume";

        private readonly AudioSource _audioSource;

        private float _volume;

        public MusicPlayer(AudioSource audioSource, AudioConfig config)
        {
            _audioSource = audioSource;
            Volume = PlayerPrefs.GetFloat(VolumeKey, config.DefaultMusicVolume);
        }

        public float Volume
        {
            get => _volume;
            set
            {
                _volume = Mathf.Clamp01(value);
                _audioSource.volume = _volume;
            }
        }

        public void Play(AudioClip clip)
        {
            _audioSource.clip = clip;
            _audioSource.Play();
        }

        public void Stop()
        {
            _audioSource.Stop();
        }

        public void Pause()
        {
            _audioSource.Pause();
        }

        public void Resume()
        {
            _audioSource.UnPause();
        }

        public void WriteVolume()
        {
            PlayerPrefs.SetFloat(VolumeKey, _volume);
            PlayerPrefs.Save();
        }
    }
}