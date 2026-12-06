using _Project.Code.App.Game.PauseSystem;
using _Project.Code.Data.Audio;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace _Project.Code.App.Game.Audio
{
    public sealed class MusicPlayer : IPausable
    {
        private const string VolumeKey = "MusicVolume";

        private readonly AudioConfig _config;

        private EventInstance _music;
        private VCA _musicVca;
        private float _volume;

        public MusicPlayer(AudioConfig config)
        {
            _config = config;
            _volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, config.DefaultMusicVolume));
        }

        public float Volume
        {
            get => _volume;
            set
            {
                _volume = Mathf.Clamp01(value);
                ApplyVolume();
            }
        }

        public void Play(EventReference music)
        {
            Stop();

            if (music.IsNull)
            {
                return;
            }

            ApplyVolume();
            _music = RuntimeManager.CreateInstance(music);
            _music.start();
        }

        public void Stop()
        {
            if (!_music.isValid())
            {
                return;
            }

            _music.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            _music.release();
            _music.clearHandle();
        }

        public void Pause()
        {
            _music.setPaused(true);
        }

        public void Resume()
        {
            _music.setPaused(false);
        }

        public void WriteVolume()
        {
            PlayerPrefs.SetFloat(VolumeKey, _volume);
            PlayerPrefs.Save();
        }

        private void ApplyVolume()
        {
            if (!RuntimeManager.IsInitialized)
            {
                return;
            }

            if (!_musicVca.isValid())
            {
                RuntimeManager.StudioSystem.getVCA(_config.MusicVcaPath, out _musicVca);
            }

            _musicVca.setVolume(_volume);
        }
    }
}