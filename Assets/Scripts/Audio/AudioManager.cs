using UnityEngine;

namespace BlockClash.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string PrefKeyVolume = "BLOCK_CLASH_SFX_VOLUME";
        private const string PrefKeyMuted = "BLOCK_CLASH_SFX_MUTED";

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
            Volume = PlayerPrefs.GetFloat(PrefKeyVolume, 1.0f);
            IsMuted = PlayerPrefs.GetInt(PrefKeyMuted, 0) == 1;
            ApplyAudioSettings();
        }

        public void SetVolume(float volume)
        {
            Volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefKeyVolume, Volume);
            ApplyAudioSettings();
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(PrefKeyMuted, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioSettings();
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
