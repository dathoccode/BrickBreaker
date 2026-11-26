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

        [Header("Escalating Streak SFX")]
        [SerializeField] private AudioClip[] streakClips;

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

            if (streakClips != null)
            {
                for (int i = 0; i < streakClips.Length; i++)
                {
                    PrewarmClip(streakClips[i]);
                }
            }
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
            if (CloudDataManager.Instance != null 
                && CloudDataManager.Instance.CurrentPlayer != null 
                && CloudDataManager.Instance.CurrentPlayer.config != null)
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
            PlayClip(blockPickupClip);
        }

        public void PlayPlace()
        {
            PlayClip(blockPlaceClip);
        }

        public void PlayLineClear(int linesCount)
        {
            PlayClip(lineClearClip);
        }

        public void PlayScoreStreak(int streak)
        {
            int safeStreak = Mathf.Max(1, streak);
            AudioClip streakClip = GetStreakClipForTier(safeStreak);
            PlayClip(streakClip != null ? streakClip : lineClearClip);
        }

        public void PlayCombo()
        {
            PlayScoreStreak(2);
        }

        public void PlayGameOver()
        {
            PlayClip(gameOverClip);
        }

        public void PlayButtonClick()
        {
            PlayClip(buttonClickClip);
        }

        private AudioClip GetStreakClipForTier(int streakTier)
        {
            if (streakClips != null && streakClips.Length > 0)
            {
                int index = Mathf.Clamp(streakTier - 1, 0, streakClips.Length - 1);
                if (streakClips[index] != null)
                {
                    return streakClips[index];
                }
            }
            return comboClip != null ? comboClip : lineClearClip;
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip == null || sfxSource == null || IsMuted || Volume <= 0.001f) return;

            sfxSource.PlayOneShot(clip, Volume);
        }
    }
}
