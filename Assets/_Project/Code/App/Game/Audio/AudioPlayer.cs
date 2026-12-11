using System;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.Data.Audio;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer.Unity;

namespace _Project.Code.App.Game.Audio
{
    public sealed class AudioPlayer : IInitializable, IDisposable, IPausable
    {
        private const string VolumeKey = "MusicVolume";
        private const float ParameterOff = 0f;
        private const float ParameterOn = 1f;

        private readonly AudioConfig _config;

        private EventInstance _music;
        
        private VCA _musicVca;
        private bool _hasLookedUpVca;
        private float _volume;

        public float Volume
        {
            get => _volume;
            set
            {
                _volume = Mathf.Clamp01(value);
                ApplyVolume();
            }
        }

        public AudioPlayer(AudioConfig config)
        {
            _config = config;
            _volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, config.DefaultMusicVolume));
        }

        public void Initialize()
        {
            SceneManager.sceneLoaded += AttachClicks;
        }

        public void Dispose()
        {
            SceneManager.sceneLoaded -= AttachClicks;
        }

        public void Play(EventReference music)
        {
            Stop();

            if (music.IsNull)
            {
                return;
            }

            _music = RuntimeManager.CreateInstance(music);
            ApplyVolume();
            _music.start();
        }

        public void Stop()
        {
            Stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        }

        public void FadeOut()
        {
            Stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        }

        public void MarkPrepPhaseEnded()
        {
            SetParameter(_config.PrepPhaseEndsParameter, ParameterOn);
        }

        public void Pause()
        {
            SetParameter(_config.GamePausedParameter, ParameterOn);
        }

        public void Resume()
        {
            SetParameter(_config.GamePausedParameter, ParameterOff);
        }

        public void WriteVolume()
        {
            PlayerPrefs.SetFloat(VolumeKey, _volume);
            PlayerPrefs.Save();
        }

        public void PlayClick()
        {
            RuntimeManager.PlayOneShot(_config.ClickSound);
        }

        public void PlayScan()
        {
            RuntimeManager.PlayOneShot(_config.ScanSound);
        }

        private void Stop(FMOD.Studio.STOP_MODE mode)
        {
            if (!_music.isValid())
            {
                return;
            }

            _music.stop(mode);
            _music.release();
            _music.clearHandle();
        }

        private void ApplyVolume()
        {
            if (!RuntimeManager.IsInitialized)
            {
                return;
            }

            if (!_hasLookedUpVca)
            {
                _hasLookedUpVca = true;
                FMOD.RESULT result = RuntimeManager.StudioSystem.getVCA(_config.MusicVcaPath, out _musicVca);
                if (result != FMOD.RESULT.OK)
                {
                    Debug.LogWarning($"Music VCA '{_config.MusicVcaPath}' not found ({result}), volume goes to the music event.");
                }
            }

            if (_musicVca.isValid())
            {
                _musicVca.setVolume(_volume);
                return;
            }

            if (_music.isValid())
            {
                _music.setVolume(_volume);
            }
        }

        private void SetParameter(string parameterName, float value)
        {
            if (!_music.isValid())
            {
                return;
            }

            FMOD.RESULT result = _music.setParameterByName(parameterName, value);
            if (result != FMOD.RESULT.OK)
            {
                Debug.LogWarning($"Music parameter '{parameterName}' was not set ({result}).");
            }
        }

        private void AttachClicks(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                {
                    button.onClick.AddListener(PlayClick);
                }
            }
        }
    }
}