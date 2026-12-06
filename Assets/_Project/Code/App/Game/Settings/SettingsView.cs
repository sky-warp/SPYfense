using _Project.Code.App.Game.Audio;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace _Project.Code.App.Game.Settings
{
    [DisallowMultipleComponent]
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Slider _musicVolumeSlider;

        private MusicPlayer _musicPlayer;

        [Inject]
        public void Construct(MusicPlayer musicPlayer)
        {
            _musicPlayer = musicPlayer;
        }

        private void Awake()
        {
            _panel.SetActive(false);
            _openButton.onClick.AddListener(Show);
            _closeButton.onClick.AddListener(Hide);
            _musicVolumeSlider.onValueChanged.AddListener(ChangeMusicVolume);
        }

        private void OnDestroy()
        {
            _openButton.onClick.RemoveListener(Show);
            _closeButton.onClick.RemoveListener(Hide);
            _musicVolumeSlider.onValueChanged.RemoveListener(ChangeMusicVolume);
            _musicPlayer?.WriteVolume();
        }

        private void Show()
        {
            _musicVolumeSlider.SetValueWithoutNotify(_musicPlayer.Volume);
            _panel.SetActive(true);
        }

        private void Hide()
        {
            _panel.SetActive(false);
            _musicPlayer.WriteVolume();
        }

        private void ChangeMusicVolume(float volume)
        {
            _musicPlayer.Volume = volume;
        }
    }
}