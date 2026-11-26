using UnityEngine;
using BlockClash.Cloud;

namespace BlockClash.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Clips")]
        [SerializeField] private AudioClip blockPickupClip;
        [SerializeField] private AudioClip blockPlaceClip;
        [SerializeField] private AudioClip lineClearClip;
        [SerializeField] private AudioClip comboClip;
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField] private AudioClip buttonClickClip;

        private AudioSource sfxSource;

        public float Volume { get; private set; } = 1.0f;
        public bool IsMuted { get; private set; } = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            PrewarmAudioClips();
            LoadAudioSettings();
        }

        private void Start()
        {
            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded += HandlePlayerDataLoaded;
                if (CloudDataManager.Instance.CurrentPlayer != null)
                {
                    HandlePlayerDataLoaded(CloudDataManager.Instance.CurrentPlayer);
                }
            }
        }

        private void OnDestroy()
        {
            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded -= HandlePlayerDataLoaded;
            }
        }

        private void HandlePlayerDataLoaded(PlayerData data)
        {
            if (data == null || data.config == null) return;
            Volume = Mathf.Clamp01(data.config.sfxVolume);
            IsMuted = data.config.sfxMuted;
            ApplyAudioSettings();
        }

        private void PrewarmAudioClips()
        {
            PrewarmClip(blockPickupClip);
            PrewarmClip(blockPlaceClip);
            PrewarmClip(lineClearClip);
            PrewarmClip(comboClip);
            PrewarmClip(gameOverClip);
            PrewarmClip(buttonClickClip);
        }

        private static void PrewarmClip(AudioClip clip)
        {
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            {
                clip.LoadAudioData();
            }
        }

        public void LoadAudioSettings()
        {
            if (CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null && CloudDataManager.Instance.CurrentPlayer.config != null)
            {
                Volume = Mathf.Clamp01(CloudDataManager.Instance.CurrentPlayer.config.sfxVolume);
                IsMuted = CloudDataManager.Instance.CurrentPlayer.config.sfxMuted;
            }
            ApplyAudioSettings();
        }

        public void SetVolume(float volume)
        {
            Volume = Mathf.Clamp01(volume);
            ApplyAudioSettings();

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.UpdateAudioSettings(Volume, IsMuted);
            }
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            ApplyAudioSettings();

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.UpdateAudioSettings(Volume, IsMuted);
            }
        }

        private void ApplyAudioSettings()
        {
            if (sfxSource != null)
            {
                sfxSource.volume = Volume;
                sfxSource.mute = IsMuted;
            }
        }

        public void PlayPickup()
        {
            PlayWithPitch(blockPickupClip, 0.95f, 1.05f);
        }

        public void PlayPlace()
        {
            PlayWithPitch(blockPlaceClip, 0.95f, 1.05f);
        }

        public void PlayLineClear(int linesCount)
        {
            float pitch = 1.0f + (linesCount - 1) * 0.1f;
            PlayWithPitch(lineClearClip, pitch, pitch);
        }

        public void PlayCombo()
        {
            PlayWithPitch(comboClip, 1.05f, 1.15f);
        }

        public void PlayGameOver()
        {
            PlayWithPitch(gameOverClip, 1.0f, 1.0f);
        }

        public void PlayButtonClick()
        {
            PlayWithPitch(buttonClickClip, 1.0f, 1.0f);
        }

        private void PlayWithPitch(AudioClip clip, float minPitch, float maxPitch)
        {
            if (clip == null || sfxSource == null || IsMuted || Volume <= 0.001f) return;

            sfxSource.pitch = Random.Range(minPitch, maxPitch);
            sfxSource.PlayOneShot(clip, Volume);
        }
    }
}
