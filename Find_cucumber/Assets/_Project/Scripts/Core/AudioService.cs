using UnityEngine;

namespace FindCucumber.Core
{
    public class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }

        [Header("Default Music")]
        public AudioClip menuMusic;

        [Header("Sound Effects")]
        public AudioClip sfxItemFound;
        public AudioClip sfxCategoryComplete;
        public AudioClip sfxCucumberUnlock;
        public AudioClip sfxLevelComplete;
        public AudioClip sfxHint;
        public AudioClip sfxMiss;
        public AudioClip sfxUiClick;
        public AudioClip sfxCardSelect;
        public AudioClip sfxCoin;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private float _comboPitch = 1f;
        private float _lastFindTime = -10f;

        public bool MusicEnabled => SaveService.Data.musicEnabled;
        public bool SfxEnabled => SaveService.Data.sfxEnabled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.volume = 0.45f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = 0.85f;

            ApplyVolumes();
        }

        public void ApplyVolumes()
        {
            if (_musicSource != null)
            {
                _musicSource.mute = !SaveService.Data.musicEnabled;
            }
            if (_sfxSource != null)
            {
                _sfxSource.mute = !SaveService.Data.sfxEnabled;
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            SaveService.SetMusicEnabled(enabled);
            ApplyVolumes();
        }

        public void SetSfxEnabled(bool enabled)
        {
            SaveService.SetSfxEnabled(enabled);
            ApplyVolumes();
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null) clip = menuMusic;
            if (clip == null || _musicSource == null) return;

            if (_musicSource.clip == clip && _musicSource.isPlaying)
            {
                ApplyVolumes();
                return;
            }

            _musicSource.clip = clip;
            _musicSource.loop = true;
            _musicSource.Play();
            ApplyVolumes();
        }

        private void PlayOneShot(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (!SfxEnabled || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volumeScale);
        }

        public void PlayItemFound()
        {
            if (Time.unscaledTime - _lastFindTime < 4.5f)
            {
                _comboPitch = Mathf.Min(1.28f, _comboPitch + 0.06f);
            }
            else
            {
                _comboPitch = 1f;
            }
            _lastFindTime = Time.unscaledTime;
            PlayOneShot(sfxItemFound, 0.9f, _comboPitch);
        }

        public void PlayCategoryComplete()
        {
            PlayOneShot(sfxCategoryComplete, 1.0f, 1.0f);
        }

        public void PlayCucumberUnlock()
        {
            PlayOneShot(sfxCucumberUnlock, 1.0f, 1.0f);
        }

        public void PlayLevelComplete()
        {
            PlayOneShot(sfxLevelComplete, 1.0f, 1.0f);
        }

        public void PlayHint()
        {
            PlayOneShot(sfxHint, 0.85f, 1.0f);
        }

        public void PlayMiss()
        {
            PlayOneShot(sfxMiss, 0.45f, Random.Range(0.92f, 1.08f));
        }

        public void PlayUiClick()
        {
            PlayOneShot(sfxUiClick, 0.75f, Random.Range(0.96f, 1.04f));
        }

        public void PlayCardSelect()
        {
            PlayOneShot(sfxCardSelect, 0.9f, 1.0f);
        }

        public void PlayCoin()
        {
            PlayOneShot(sfxCoin, 0.95f, 1.0f);
        }
    }
}
